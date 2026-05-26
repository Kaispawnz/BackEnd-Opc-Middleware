using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Opc.ApiGateway.Data.Entities
{
    [Table("opc_command_queue", Schema = "opc")]
    public class OpcCommandQueue
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("command_id")]
        public long CommandId { get; set; }

        [Column("tag")]
        [StringLength(255)]
        public string Tag { get; set; } = string.Empty;

        [Column("device_name")]
        [StringLength(100)]
        public string? DeviceName { get; set; }

        [Column("value")]
        public string? Value { get; set; }

        [Column("status")]
        [StringLength(50)]
        public string Status { get; set; } = "Pending";

        [Column("created_timestamp")]
        public DateTime CreatedTimestamp { get; set; }

        [Column("processed_timestamp")]
        public DateTime? ProcessedTimestamp { get; set; }

        [Column("error_message")]
        public string? ErrorMessage { get; set; }
    }
}
