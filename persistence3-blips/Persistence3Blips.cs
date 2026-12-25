using System;
using System.Collections.Generic;
using System.Reflection;
using GTA;
using GTA.Math;
using Persistence3;
using Persistence = Persistence3.Persistence3;

namespace Persistence3Blips
{
    [RequireScript(typeof(Persistence))]
    public class Persistence3Blips : Script
    {
        private sealed class Marker
        {
            public CarData Car;
            public Blip Blip;
            public Vector3 Position;
            public Vector3 SavedPosition;
            public int Owner;
        }

        private static readonly FieldInfo Vehicles = typeof(Persistence).GetField(
            "vehicles", BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly Dictionary<int, Marker> markers = new Dictionary<int, Marker>();
        private readonly List<int> removed = new List<int>();

        public Persistence3Blips()
        {
            if (Vehicles == null || Vehicles.FieldType != typeof(Dictionary<int, CarData>))
                throw new MissingFieldException("Expected Persistence3 1.1.2 vehicles dictionary");

            Interval = 250;
            Tick += OnTick;
            Aborted += OnAborted;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (Persistence.Instance == null) return;
            var cars = (Dictionary<int, CarData>)Vehicles.GetValue(Persistence.Instance);

            removed.Clear();
            foreach (var pair in markers)
            {
                CarData current;
                if (!cars.TryGetValue(pair.Key, out current) || current != pair.Value.Car)
                    removed.Add(pair.Key);
            }

            foreach (int id in removed)
            {
                DeleteBlip(markers[id].Blip);
                markers.Remove(id);
            }

            foreach (var pair in cars)
            {
                CarData car = pair.Value;
                Marker marker;
                if (!markers.TryGetValue(pair.Key, out marker))
                {
                    marker = new Marker { Car = car, Position = car.Position };
                    markers.Add(pair.Key, marker);
                }

                // Despawning clears car.vehicle without necessarily updating the save.
                Vector3 position = marker.Position;
                if (car.IsSpawned()) position = car.vehicle.Position;
                else if (marker.SavedPosition != car.Position) position = car.Position;
                marker.SavedPosition = car.Position;

                if (marker.Blip == null || !marker.Blip.Exists() || marker.Owner != car.OwnerCharacterHash)
                {
                    DeleteBlip(marker.Blip);
                    marker.Blip = CreateVehicleBlip(car, position);
                    marker.Owner = car.OwnerCharacterHash;
                }
                else if (position != marker.Position) marker.Blip.Position = position;
                marker.Position = position;
            }
        }

        private void OnAborted(object sender, EventArgs e)
        {
            foreach (Marker marker in markers.Values) DeleteBlip(marker.Blip);
            markers.Clear();
        }

        private static void DeleteBlip(Blip blip)
        {
            if (blip != null && blip.Exists()) blip.Delete();
        }

        private static Blip CreateVehicleBlip(CarData car, Vector3 position)
        {
            Blip blip = Blip.Create(position);
            if (blip == null || !blip.Exists()) return null;

            long hash;
            long.TryParse(car.Model, out hash);
            int modelHash = unchecked((int)hash);
            blip.Sprite = GetBlipSprite(modelHash);
            blip.Color = GetBlipColor(car.OwnerCharacterHash);
            blip.Scale = 0.8f;
            blip.IsShortRange = true;
            blip.Name = BuildBlipName(car, modelHash);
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

        private static string BuildBlipName(CarData car, int modelHash)
        {
            string label = null;
            if (modelHash != 0)
            {
                Model model = new Model(modelHash);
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
                label = string.IsNullOrEmpty(car.NumberPlate) ? "Persisted Vehicle" : "Persisted Vehicle " + car.NumberPlate;
            }

            string owner = GetOwnerName(car.OwnerCharacterHash);
            return string.IsNullOrEmpty(owner) ? label : label + " (" + owner + ")";
        }
    }
}
