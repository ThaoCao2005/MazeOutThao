using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MazeOut.EditorTools
{
    // Required members distinguish omitted coordinates from valid zeroes.
    [DataContract]
    internal sealed class ArrowLevelJson
    {
        [DataContract]
        struct Cell
        {
            [DataMember(IsRequired = true)] public int x;
            [DataMember(IsRequired = true)] public int y;
        }

        [DataContract]
        sealed class Path
        {
            [DataMember(IsRequired = true)] public Cell[] cells;
        }

        [DataMember(Order = 0, IsRequired = true)] int version;
        [DataMember(Order = 1)] int levelId;
        [DataMember(Order = 2, IsRequired = true)] int width;
        [DataMember(Order = 3, IsRequired = true)] int height;
        [DataMember(Order = 4, IsRequired = true)] int timeLimitSeconds;
        [DataMember(Order = 5, IsRequired = true)] Cell[] walls;
        [DataMember(Order = 6, IsRequired = true)] Path[] arrows;
        // Optional for version 1 files written before difficulty was added.
        [DataMember(Order = 7)] int difficulty;

        static Cell[] Encode(Vector2Int[] cells) =>
            Array.ConvertAll(cells, p => new Cell { x = p.x, y = p.y });

        static Vector2Int[] Decode(Cell[] cells) =>
            Array.ConvertAll(cells, p => new Vector2Int(p.x, p.y));

        public static string Export(ArrowLevel level)
        {
            int.TryParse(Regex.Match(level.name, @"[0-9]+$").Value, out int id);
            var data = new ArrowLevelJson
            {
                version = 1, levelId = id,
                difficulty = (int)level.difficulty,
                width = level.width, height = level.height,
                timeLimitSeconds = level.timeLimitSeconds,
                walls = Encode(level.walls),
                arrows = level.arrows.Select(a => new Path { cells = Encode(a.cells) }).ToArray()
            };
            using (var stream = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true, "  "))
                    new DataContractJsonSerializer(typeof(ArrowLevelJson)).WriteObject(writer, data);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        public static ArrowLevelJson ParseValidated(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Empty JSON.");
            json = json.Trim();
            // Mono's data contract reader coerces some malformed inputs, including
            // an empty object supplied where an array is expected.
            if (!json.StartsWith("{") || !json.EndsWith("}") ||
                Regex.IsMatch(json, @"}\s*{|,\s*[}\]]|:\s*(?:""|-?0[0-9])"))
                throw new ArgumentException("Expected one JSON object with integer values and no trailing commas.");
            if (Regex.IsMatch(json, @"""(?:walls|arrows|cells)""\s*:(?!\s*\[)"))
                throw new ArgumentException("Walls, arrows and cell lists must be JSON arrays.");

            ArrowLevelJson data;
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                data = (ArrowLevelJson)new DataContractJsonSerializer(typeof(ArrowLevelJson)).ReadObject(stream);
            if (data.version != 1) throw new ArgumentException("Expected level format version 1.");
            if (!Enum.IsDefined(typeof(ArrowLevel.Difficulty), data.difficulty))
                throw new ArgumentException("Difficulty must be 0 (Normal), 1 (Hard) or 2 (Super Hard).");
            if (data.levelId < 0) throw new ArgumentException("Level ID cannot be negative.");
            if (data.width <= 0 || data.height <= 0 || (long)data.width * data.height > 65536)
                throw new ArgumentException("Use positive dimensions with at most 65,536 cells.");
            if (data.timeLimitSeconds <= 0 || data.timeLimitSeconds > int.MaxValue - ArrowRound.BonusSeconds)
                throw new ArgumentException("Invalid time limit in seconds.");
            if (data.walls == null || data.arrows == null || data.arrows.Any(a => a?.cells == null))
                throw new ArgumentException("Walls, arrows and cell lists must be arrays.");

            // Only the temporary level sees untrusted data. Use the gameplay rules and solver.
            var candidate = ScriptableObject.CreateInstance<ArrowLevel>();
            try
            {
                data.ApplyTo(candidate);
                candidate.ValidateSolution();
                return data;
            }
            finally { UnityEngine.Object.DestroyImmediate(candidate); }
        }

        public void ApplyTo(ArrowLevel target)
        {
            // The destination asset's name determines progression, regardless of levelId.
            target.width = width;
            target.difficulty = (ArrowLevel.Difficulty)difficulty;
            target.height = height;
            target.timeLimitSeconds = timeLimitSeconds;
            target.walls = Decode(walls);
            target.arrows = arrows.Select(a => new ArrowLevel.Path { cells = Decode(a.cells) }).ToArray();
        }
    }
}
