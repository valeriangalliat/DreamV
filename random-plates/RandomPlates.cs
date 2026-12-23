using System;
using GTA;

public sealed class RandomPlates : Script
{
    private const string Placeholder = "46EEK572";
    private readonly Random random = new Random();
    private int lastVehicle;

    public RandomPlates()
    {
        Interval = 500;
        Tick += OnTick;
    }

    private void OnTick(object sender, EventArgs args)
    {
        Ped player = Game.Player.Character;
        Vehicle vehicle = player.CurrentVehicle;
        if (vehicle == null || vehicle.Driver != player)
        {
            lastVehicle = 0;
            return;
        }

        if (vehicle.Handle == lastVehicle) return;
        lastVehicle = vehicle.Handle;
        if (vehicle.Mods.LicensePlate != Placeholder) return;

        string plate;
        do
        {
            plate = string.Format("{0:D2}{1}{2}{3}{4:D3}", random.Next(100),
                Letter(), Letter(), Letter(), random.Next(1000));
        }
        while (plate == Placeholder);

        vehicle.Mods.LicensePlate = plate;
    }

    private char Letter()
    {
        return (char)('A' + random.Next(26));
    }
}
