using Ringside.Career;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>
    /// Unity side of the career SaveStore: JsonUtility. CareerSave and everything under it is plain
    /// [Serializable] classes with public fields and List&lt;T&gt; only (see SaveSchemaTests), which is
    /// exactly what JsonUtility supports.
    /// </summary>
    public sealed class JsonSaveSerializer : ISaveSerializer
    {
        readonly bool _pretty;
        public JsonSaveSerializer(bool pretty = false) { _pretty = pretty; }

        public string Serialize(CareerSave save) => JsonUtility.ToJson(save, _pretty);

        public CareerSave Deserialize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            return JsonUtility.FromJson<CareerSave>(text);
        }
    }
}
