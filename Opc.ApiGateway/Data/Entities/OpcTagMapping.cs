using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Opc.ApiGateway.Data.Entities
{
    [Table("opc_tag_mappings", Schema = "opc")]
    public class OpcTagMapping
    {
        [Key]
        [Column("mapping_id")]
        public int MappingId { get; set; }

        [Column("device_type")]
        [StringLength(50)]
        public string DeviceType { get; set; } = string.Empty;

        [Column("logical_key")]
        [StringLength(100)]
        public string LogicalKey { get; set; } = string.Empty;

        [Column("tag_suffix")]
        [StringLength(255)]
        public string TagSuffix { get; set; } = string.Empty;

        [Column("data_type")]
        [StringLength(50)]
        public string DataType { get; set; } = "String";
    }
}
