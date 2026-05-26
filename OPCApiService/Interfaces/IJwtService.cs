namespace OPCApiService.Interfaces
{
    public interface IJwtService
    {
        string CreateToken(string username, string? channel);
    }
}
