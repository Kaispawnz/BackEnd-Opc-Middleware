using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Opc.ApiGateway.Data.Entities
{
    [Table("opc_user_commands", Schema = "opc")]
    public class OpcUserCommand
    {
        [Key]
        [Column("command_id")]
        public long CommandId { get; set; }

        [Column("device_name")]
        [StringLength(100)]
        public string DeviceName { get; set; } = string.Empty;

        [Column("payload_json")]
        public string PayloadJson { get; set; } = string.Empty;

        [Column("status")]
        [StringLength(50)]
        public string Status { get; set; } = "Pending";

        [Column("created_timestamp")]
        public DateTime CreatedTimestamp { get; set; } = DateTime.Now;

        [Column("processed_timestamp")]
        public DateTime? ProcessedTimestamp { get; set; }

        [Column("error_message")]
        public string? ErrorMessage { get; set; }
    }
}
