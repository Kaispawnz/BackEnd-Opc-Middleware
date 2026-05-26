using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace OPCApiService.Helpers
{
    public class OpcChannelHeaderFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (operation.Parameters == null)
                operation.Parameters = new List<OpenApiParameter>();

            // Add Header Parameter to valid endpoints (exclude Auth/Register/Login)
            // or just add to ALL for simplicity (User can ignore it if not needed)
            
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-Opc-Channel",
                In = ParameterLocation.Header,
                Description = "Specify the OPC Channel (e.g., SHU4W_01, SHU4W_02)",
                Required = false, // Optional because some endpoints like Login don't need it
                Schema = new OpenApiSchema
                {
                    Type = "string"
                }
            });
        }
    }
}
