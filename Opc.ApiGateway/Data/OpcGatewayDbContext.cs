using Microsoft.EntityFrameworkCore;
using Opc.ApiGateway.Data.Entities;

namespace Opc.ApiGateway.Data
{
    public class OpcGatewayDbContext : DbContext
    {
        public OpcGatewayDbContext(DbContextOptions<OpcGatewayDbContext> options)
            : base(options)
        {
        }

        public DbSet<OpcDevice> Devices { get; set; } = null!;
        public DbSet<OpcUserCommand> UserCommands { get; set; } = null!;
        public DbSet<OpcEventQueue> EventQueues { get; set; } = null!;
        public DbSet<OpcTagCache> TagCaches { get; set; } = null!;
        public DbSet<OpcCommandQueue> CommandQueues { get; set; } = null!;
        public DbSet<OpcTagMapping> TagMappings { get; set; } = null!;
    }
}
