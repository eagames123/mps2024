using System.Text.Json.Serialization;

namespace Mps2024.Project.Entities.Entities.Concrete
{
    public class RemoteIp
    {
        [JsonPropertyName("ip")]
        public string IP { get; set; }

        [JsonPropertyName("geo-ip")]
        public string GeoIp { get; set; }

        [JsonPropertyName("API Help")]
        public string ApiHelp { get; set; }
    }
}
