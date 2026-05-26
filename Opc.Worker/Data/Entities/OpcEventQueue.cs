using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Opc.Worker.Data.Entities
{
    [Table("opc_event_queue", Schema = "opc")]
    public class OpcEventQueue
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("event_id")]
        public long EventId { get; set; }

        [Column("tag")]
        [StringLength(255)]
        public string Tag { get; set; } = string.Empty;

        [Column("device_name")]
        [StringLength(100)]
        public string? DeviceName { get; set; }

        [Column("value")]
        public string? Value { get; set; }

        [Column("timestamp")]
        public DateTime Timestamp { get; set; }

        [Column("is_processed")]
        public bool IsProcessed { get; set; }
        
        [Column("is_pending_confirm")]
        public bool IsPendingConfirm { get; set; }
    }
}
