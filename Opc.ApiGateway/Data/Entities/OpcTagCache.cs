using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Opc.ApiGateway.Data.Entities
{
    [Table("opc_tag_cache", Schema = "opc")]
    public class OpcTagCache
    {
        [Key]
        [Column("tag")]
        [StringLength(255)]
        public string Tag { get; set; } = string.Empty;

        [Column("device_name")]
        [StringLength(100)]
        public string? DeviceName { get; set; }

        [Column("value")]
        public string? Value { get; set; }

        [Column("quality")]
        [StringLength(50)]
        public string? Quality { get; set; }

        [Column("timestamp")]
        public DateTime Timestamp { get; set; }
    }
}
