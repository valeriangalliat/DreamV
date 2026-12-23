using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using GTA;
using GTA.Math;

namespace Persistence3Blips
{
    public class Persistence3Blips : Script
    {
        private sealed class BlipEntry
        {
            public DateTime LastWriteUtc;
            public Vector3 SavedPosition;
            public Vector3 Position;
            public Vehicle Vehicle;
            public int ModelHash;
            public int OwnerHash;
            public string Plate;
            public Blip Blip;
        }

        private static readonly Regex PositionRegex = new Regex(
            "\"Position\"\\s*:\\s*\\{[^{}]*\"X\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?)[^{}]*\"Y\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?)[^{}]*\"Z\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?)",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex ModelRegex = new Regex(
            "\"Model\"\\s*:\\s*\"?(-?\\d+)\"?",
            RegexOptions.Compiled);

        private static readonly Regex PlateRegex = new Regex(
            "\"NumberPlate\"\\s*:\\s*\"([^\"]*)\"",
            RegexOptions.Compiled);

        private static readonly Regex OwnerRegex = new Regex(
            "\"OwnerCharacterHash\"\\s*:\\s*(-?\\d+)",
            RegexOptions.Compiled);

        private readonly Dictionary<string, BlipEntry> entries =
            new Dictionary<string, BlipEntry>(StringComparer.OrdinalIgnoreCase);

        private readonly string vehiclesDir;
        private const int TickMs = 250;
        private int ticksUntilScan;

        public Persistence3Blips()
        {
            string scriptsDir = Path.GetDirectoryName(Filename);
            vehiclesDir = Path.Combine(scriptsDir ?? "scripts", "Persistence3");
            Interval = TickMs;
            Tick += OnTick;
            Aborted += OnAborted;
        }

        private void OnTick(object sender, EventArgs e)
        {
            bool scan = ticksUntilScan-- <= 0;
            if (scan)
            {
                ticksUntilScan = 2000 / TickMs - 1;
                RefreshFiles();
            }

            foreach (BlipEntry entry in entries.Values)
            {
                if (entry.Vehicle != null && (!entry.Vehicle.Exists() ||
                    (scan && !Matches(entry, entry.Vehicle))))
                {
                    entry.Vehicle = null;
                }
            }

            if (scan) FindVehicles();

            foreach (BlipEntry entry in entries.Values)
            {
                if (entry.Vehicle == null) continue;
                Vector3 position = entry.Vehicle.Position;
                if (position == entry.Position) continue;
                entry.Position = position;
                if (entry.Blip != null && entry.Blip.Exists()) entry.Blip.Position = position;
            }
        }

        private static bool Matches(BlipEntry entry, Vehicle vehicle)
        {
            return entry.Plate.Length > 0 && entry.ModelHash == vehicle.Model.Hash &&
                string.Equals(entry.Plate, (vehicle.Mods.LicensePlate ?? "").Trim(),
                    StringComparison.OrdinalIgnoreCase);
        }

        private void FindVehicles()
        {
            var claimed = new HashSet<int>();
            var models = new HashSet<int>();
            foreach (BlipEntry entry in entries.Values)
            {
                if (entry.Vehicle != null) claimed.Add(entry.Vehicle.Handle);
                else if (entry.ModelHash != 0 && entry.Plate.Length > 0) models.Add(entry.ModelHash);
            }
            if (models.Count == 0) return;

            // A vehicle can only belong to its nearest matching save. Keep tracked
            // saves in the comparison so a duplicate cannot steal their respawn.
            var candidates = new Dictionary<BlipEntry, List<Vehicle>>();
            foreach (Vehicle vehicle in World.GetAllVehicles())
            {
                if (claimed.Contains(vehicle.Handle) || !vehicle.Exists() ||
                    !models.Contains(vehicle.Model.Hash)) continue;

                BlipEntry nearest = null;
                float best = float.MaxValue, second = float.MaxValue;
                foreach (BlipEntry entry in entries.Values)
                {
                    if (!Matches(entry, vehicle)) continue;
                    float distance = entry.Position.DistanceTo(vehicle.Position);
                    if (distance < best)
                    {
                        second = best;
                        best = distance;
                        nearest = entry;
                    }
                    else if (distance < second) second = distance;
                }
                if (nearest == null || nearest.Vehicle != null || second - best < 5f) continue;
                List<Vehicle> list;
                if (!candidates.TryGetValue(nearest, out list))
                    candidates[nearest] = list = new List<Vehicle>();
                list.Add(vehicle);
            }

            foreach (var pair in candidates)
            {
                if (pair.Value.Count == 1) pair.Key.Vehicle = pair.Value[0];
            }
        }

        private void RefreshFiles()
        {
            if (!Directory.Exists(vehiclesDir))
            {
                ClearAllBlips();
                return;
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(vehiclesDir, "vehicle_*.json");
            }
            catch
            {
                return;
            }

            HashSet<string> currentFiles = new HashSet<string>(files, StringComparer.OrdinalIgnoreCase);

            List<string> removed = new List<string>();
            foreach (string key in entries.Keys)
            {
                if (!currentFiles.Contains(key))
                {
                    removed.Add(key);
                }
            }

            foreach (string key in removed)
            {
                DeleteBlip(entries[key].Blip);
                entries.Remove(key);
            }

            foreach (string file in files)
            {
                DateTime lastWrite;
                try
                {
                    lastWrite = File.GetLastWriteTimeUtc(file);
                }
                catch
                {
                    continue;
                }

                BlipEntry existing;
                if (entries.TryGetValue(file, out existing))
                {
                    if (existing.LastWriteUtc == lastWrite)
                    {
                        if (existing.Blip == null || !existing.Blip.Exists())
                        {
                            existing.Blip = CreateVehicleBlip(existing);
                        }
                        continue;
                    }
                }

                BlipEntry parsed = ParseVehicleFile(file, lastWrite);
                if (parsed != null)
                {
                    if (existing != null)
                    {
                        if (existing.ModelHash == parsed.ModelHash &&
                            string.Equals(existing.Plate, parsed.Plate, StringComparison.OrdinalIgnoreCase))
                        {
                            parsed.Vehicle = existing.Vehicle;
                            if (parsed.Vehicle != null || parsed.SavedPosition == existing.SavedPosition)
                                parsed.Position = existing.Position;
                        }
                        DeleteBlip(existing.Blip);
                    }
                    parsed.Blip = CreateVehicleBlip(parsed);
                    entries[file] = parsed;
                }
            }
        }

        private void OnAborted(object sender, EventArgs e)
        {
            ClearAllBlips();
        }

        private void ClearAllBlips()
        {
            foreach (BlipEntry entry in entries.Values)
            {
                DeleteBlip(entry.Blip);
            }
            entries.Clear();
        }

        private static void DeleteBlip(Blip blip)
        {
            if (blip != null && blip.Exists())
            {
                blip.Delete();
            }
        }

        private static BlipEntry ParseVehicleFile(string path, DateTime lastWrite)
        {
            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch
            {
                return null;
            }

            Match posMatch = PositionRegex.Match(json);
            if (!posMatch.Success)
            {
                return null;
            }

            float x, y, z;
            if (!float.TryParse(posMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                !float.TryParse(posMatch.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                !float.TryParse(posMatch.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out z))
            {
                return null;
            }

            int modelHash = 0;
            Match modelMatch = ModelRegex.Match(json);
            long rawModel;
            if (modelMatch.Success && long.TryParse(modelMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out rawModel))
            {
                modelHash = unchecked((int)rawModel);
            }

            int ownerHash = 0;
            Match ownerMatch = OwnerRegex.Match(json);
            long rawOwner;
            if (ownerMatch.Success && long.TryParse(ownerMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out rawOwner))
            {
                ownerHash = unchecked((int)rawOwner);
            }

            string plate = string.Empty;
            Match plateMatch = PlateRegex.Match(json);
            if (plateMatch.Success)
            {
                plate = plateMatch.Groups[1].Value.Trim();
            }

            return new BlipEntry
            {
                LastWriteUtc = lastWrite,
                SavedPosition = new Vector3(x, y, z),
                Position = new Vector3(x, y, z),
                ModelHash = modelHash,
                OwnerHash = ownerHash,
                Plate = plate
            };
        }

        private static Blip CreateVehicleBlip(BlipEntry entry)
        {
            Blip blip = Blip.Create(entry.Position);
            if (blip == null || !blip.Exists())
            {
                return null;
            }

            blip.Sprite = GetBlipSprite(entry.ModelHash);
            blip.Color = GetBlipColor(entry.OwnerHash);
            blip.Scale = 0.8f;
            blip.IsShortRange = true;
            blip.Name = BuildBlipName(entry);
            return blip;
        }

        private static BlipSprite GetBlipSprite(int modelHash)
        {
            if (modelHash != 0)
            {
                Model model = new Model(modelHash);
                if (model.IsValid)
                {
                    if (model.IsHelicopter) return BlipSprite.Helicopter;
                    if (model.IsPlane) return BlipSprite.Plane;
                    if (model.IsBoat || model.IsJetSki) return BlipSprite.Boat;
                    if (model.IsBike || model.IsBicycle || model.IsQuadBike) return BlipSprite.PersonalVehicleBike;
                }
            }
            return BlipSprite.PersonalVehicleCar;
        }

        private static BlipColor GetBlipColor(int ownerHash)
        {
            uint hash = unchecked((uint)ownerHash);
            if (hash == (uint)PedHash.Michael) return BlipColor.Blue;
            if (hash == (uint)PedHash.Franklin) return BlipColor.Green;
            if (hash == (uint)PedHash.Trevor) return BlipColor.Orange;
            return BlipColor.White;
        }

        private static string GetOwnerName(int ownerHash)
        {
            uint hash = unchecked((uint)ownerHash);
            if (hash == (uint)PedHash.Michael) return "Michael";
            if (hash == (uint)PedHash.Franklin) return "Franklin";
            if (hash == (uint)PedHash.Trevor) return "Trevor";
            return null;
        }

        private static string BuildBlipName(BlipEntry entry)
        {
            string label = null;
            if (entry.ModelHash != 0)
            {
                Model model = new Model(entry.ModelHash);
                if (model.IsValid)
                {
                    string displayKey = Vehicle.GetModelDisplayName(model);
                    if (!string.IsNullOrEmpty(displayKey))
                    {
                        string localized = Game.GetLocalizedString(displayKey);
                        if (!string.IsNullOrEmpty(localized) && !string.Equals(localized, "NULL", StringComparison.OrdinalIgnoreCase))
                        {
                            label = localized;
                        }
                    }
                }
            }

            if (string.IsNullOrEmpty(label))
            {
                label = string.IsNullOrEmpty(entry.Plate) ? "Persisted Vehicle" : "Persisted Vehicle " + entry.Plate;
            }

            string owner = GetOwnerName(entry.OwnerHash);
            return string.IsNullOrEmpty(owner) ? label : label + " (" + owner + ")";
        }
    }
}
