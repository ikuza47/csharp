using System.Text.Json;
using System.Xml;
using System.Xml.Serialization;

namespace Csharp_Rojko_2;

public static class RaceTransfer
{
    private static readonly JsonSerializerOptions PrettyJson = new() { WriteIndented = true };

    public static void SaveJson(string filePath, List<RaceResult> entries)
    {
        var json = JsonSerializer.Serialize(entries, PrettyJson);
        File.WriteAllText(filePath, json);
    }

    public static List<RaceResult> LoadJson(string filePath)
    {
        var raw = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<List<RaceResult>>(raw)
               ?? throw new InvalidOperationException("Не удалось разобрать JSON-файл");
    }

    public static void SaveXml(string filePath, List<RaceResult> entries)
    {
        var xmlSerializer = new XmlSerializer(typeof(List<RaceResult>));
        using var output = File.Create(filePath);
        xmlSerializer.Serialize(output, entries);
    }

    public static List<RaceResult> LoadXml(string filePath)
    {
        var readerSettings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        using var xmlReader = XmlReader.Create(filePath, readerSettings);
        var xmlSerializer = new XmlSerializer(typeof(List<RaceResult>));
        return xmlSerializer.Deserialize(xmlReader) as List<RaceResult>
               ?? throw new InvalidOperationException("Не удалось разобрать XML-файл");
    }
}
