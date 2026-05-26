using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Opc.ApiGateway.Data.Entities
{
    [Table("opc_devices", Schema = "opc")]
    public class OpcDevice
    {
        [Key]
        [Column("device_name")]
        [StringLength(100)]
        public string DeviceName { get; set; } = string.Empty;

        [Column("display_name")]
        [StringLength(255)]
        public string? DisplayName { get; set; }

        [Column("ip_address")]
        [StringLength(50)]
        public string? IpAddress { get; set; }

        [Column("is_online")]
        public bool IsOnline { get; set; }

        [Column("last_seen")]
        public DateTime? LastSeen { get; set; }

        [Column("device_type")]
        [StringLength(50)]
        public string? DeviceType { get; set; }
    }
}
