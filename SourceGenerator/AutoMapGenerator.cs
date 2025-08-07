using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Immutable;
using System.Linq;

namespace SourceGenerator
{
    [Generator]
    public class AutoMapGenerator : IIncrementalGenerator
    {
        internal const string mapToAttributeSource = @"
         using System;
    namespace SourceGenerator
    {
        [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
        public sealed class MapToAttribute : Attribute
        {
            public MapToAttribute(Type targetType)
            {
                TargetType = targetType;
            }
            public Type TargetType { get; }
        }
    }";
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            context.RegisterPostInitializationOutput(ctx =>
                ctx.AddSource("MapToAttribute.g.cs", mapToAttributeSource)
            );

            var classes = context.SyntaxProvider.ForAttributeWithMetadataName(
                    "SourceGenerator.MapToAttribute",
                    predicate: static (s, _) => s is ClassDeclarationSyntax,
                    transform: static (ctx, _) => {
                        var attribute = ctx.Attributes.First();
                        if (attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is INamedTypeSymbol targetType){
                            return new
                            {
                                Source = (INamedTypeSymbol)ctx.TargetSymbol,
                                Target = targetType
                            };
                        }
                        return null;
                    }).
                Where(x => x is not null);

            context.RegisterSourceOutput(classes, (spc, classNode) =>
            {
                var source = classNode.Source;
                var target = classNode.Target;
                var sourceCode = GenerateMappingCode(source, target);
                spc.AddSource($"{source.Name}To{target.Name}Mapping.g.cs", sourceCode);

            });
        }

        private string GenerateMappingCode(INamedTypeSymbol source, INamedTypeSymbol target)
        {
            var sourceNamespace = source.ContainingNamespace.ToDisplayString();
            var targetNamespace = target.ContainingNamespace.ToDisplayString();

            var sourceProperties = source.GetMembers().OfType<IPropertySymbol>()
                .Where(p => p.IsDefinition && !p.IsStatic && p.GetMethod is not null)
                .Select(p =>p.Name).ToImmutableHashSet();
            var targetProperties = target.GetMembers().OfType<IPropertySymbol>()
                .Where(p => p.IsDefinition && !p.IsStatic && p.GetMethod is not null)
                .Select(p => p.Name).ToImmutableHashSet();

            var sb = new System.Text.StringBuilder();
            
            foreach (var property in targetProperties)
            {
                if (sourceProperties.Contains(property))
                {
                    sb.AppendLine($@"           {property} = source.{property},");
                }
            }

            return $$"""
                //auto-generated code, do not modify
                using System;
                using {{sourceNamespace}};
                using {{targetNamespace}};

                namespace {{sourceNamespace}}
                {
                    public static class {{source.Name}}To{{target.Name}}Mapping
                    {
                        public static {{target.Name}} Map{{target.Name}}(this {{source.Name}} source)
                        {
                            if (source == null) throw new ArgumentNullException(nameof(source));
                            
                            return new {{target.Name}} 
                            {
                               {{sb}}
                            };
                        }
                    }
                }
                """;
        }
    }
}
