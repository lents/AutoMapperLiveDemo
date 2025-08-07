using SourceGenerator;
namespace AutoMapperDemo
{
    [MapTo(typeof(UserDto))] 
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Age { get; set; }
        public string Address { get; set; }
    }
    public class UserDto
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
        public string Name { get; set; }
        public int Age { get; set; }
        public string OtherData { get; set; }
    }

}
