using System;
using System.Collections.Generic;

namespace Opc.Bridge.DTOs
{
    public class DynamicTagGroup
    {
        public Dictionary<string, Dictionary<string, List<string>>> Groups { get; set; }
                = new Dictionary<string, Dictionary<string, List<string>>>();
    }
}
