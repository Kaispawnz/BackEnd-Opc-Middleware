using Microsoft.EntityFrameworkCore;
using Opc.Worker.Data.Entities;

namespace Opc.Worker.Data
{
    public class OpcWorkerDbContext : DbContext
    {
        public OpcWorkerDbContext(DbContextOptions<OpcWorkerDbContext> options)
            : base(options)
        {
        }

        public DbSet<OpcTagCache> TagCaches { get; set; } = null!;
        public DbSet<OpcEventQueue> EventQueues { get; set; } = null!;
        public DbSet<OpcCommandQueue> CommandQueues { get; set; } = null!;
        public DbSet<OpcDevice> Devices { get; set; } = null!;
        public DbSet<OpcUserCommand> UserCommands { get; set; } = null!;
        public DbSet<OpcTagMapping> TagMappings { get; set; } = null!;
    }
}
