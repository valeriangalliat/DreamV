using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;

public sealed class Landmarks : Script
{
    // Missing from the pinned ScriptHookVDotNet BlipSprite enum.
    private const BlipSprite FireStation = (BlipSprite)942;
    private const BlipSprite Mansion = (BlipSprite)948;
    private const BlipSprite MetroStation = (BlipSprite)951;

    private readonly List<Blip> blips = new List<Blip>();

    public Landmarks()
    {
        Tick += Load;
        Aborted += OnAborted;
    }

    private void Add(string name, BlipSprite icon, float x, float y, float z)
    {
        Blip blip = Blip.Create(new Vector3(x, y, z));
        if (blip == null || !blip.Exists()) return;

        blips.Add(blip);
        blip.Sprite = icon;
        blip.Color = BlipColor.White;
        blip.Scale = 0.75f;
        blip.IsShortRange = true;
        blip.Name = name;
    }

    private void OnAborted(object sender, EventArgs e)
    {
        foreach (Blip blip in blips)
            if (blip.Exists()) blip.Delete();
    }

    private void Load(object sender, EventArgs e)
    {
        Tick -= Load;

        // Gas Stations
        Add("Gas Station", BlipSprite.JerryCan, 264.0f, 2609.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 50.0f, 2776.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 1212.0f, 2657.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 2537.0f, 2593.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 2683.0f, 3264.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 1687.0f, 4929.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 1702.0f, 6418.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 180.0f, 6603.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, -90.0f, 6415.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, -2555.0f, 2334.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, -1799.0f, 803.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, -1434.0f, -274.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, -2097.0f, -320.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, -724.0f, -935.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, -526.0f, -1212.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, -71.0f, -1762.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 265.0f, -1261.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 819.0f, -1027.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 1209.0f, -1402.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 1182.0f, -330.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 620.93f, 269.29f, 103.09f);
        Add("Gas Station", BlipSprite.JerryCan, 2581.0f, 362.0f, 30.0f);
        Add("Gas Station", BlipSprite.JerryCan, 2005.0f, 3775.0f, 30.0f);

        // Medical Centers
        Add("Medical Center", BlipSprite.Hospital, 355.37f, -596.21f, 74.17f);
        Add("Medical Center", BlipSprite.Hospital, 341.01f, -1396.8f, 32.51f);
        Add("Medical Center", BlipSprite.Hospital, -468.68f, -337.11f, 91.01f);
        Add("Medical Center", BlipSprite.Hospital, 1840.82f, 3670.38f, 33.68f);
        Add("Medical Center", BlipSprite.Hospital, -243.96f, 6327.12f, 37.62f);

        // Fire Departments
        Add("Fire Department", FireStation, -644.46f, -114.09f, 37.91f);
        Add("Fire Department", FireStation, 1200.6f, -1459.13f, 34.77f);
        Add("Fire Department", FireStation, 214.89f, -1639.34f, 29.6f);
        Add("Fire Department", FireStation, -2113.49f, 2834.13f, 32.81f);
        Add("Fire Department", FireStation, 1697.68f, 3585.9f, 40.33f);
        Add("Fire Department", FireStation, -381.85f, 6121.45f, 31.48f);
        Add("Fire Department", FireStation, -1034.89f, -2383.48f, 14.09f);

        // Police Departments
        Add("Police Department", BlipSprite.PoliceStation, 447.3f, -993.1f, 73.69f);
        Add("Police Department", BlipSprite.PoliceStation, 371.22f, -1593.35f, 36.95f);
        Add("Police Department", BlipSprite.PoliceStation, 826.15f, -1290.16f, 34.37f);
        Add("Police Department", BlipSprite.PoliceStation, -1319.27f, -1521.06f, 10.97f);
        Add("Police Department", BlipSprite.PoliceStation, -1082.88f, -828.94f, 31.25f);
        Add("Police Department", BlipSprite.PoliceStation, -561.56f, -132.08f, 38.22f);
        Add("Police Department", BlipSprite.PoliceStation, 585.9f, -5.18f, 101.25f);
        Add("Police Department", BlipSprite.PoliceStation, 383.24f, 796.51f, 195.1f);
        Add("Police Department", BlipSprite.PoliceStation, 1856.94f, 3680.0f, 33.79f);
        Add("Police Department", BlipSprite.PoliceStation, -440.81f, 6007.08f, 40.26f);

        // Markets
        Add("Market", BlipSprite.HeistStore, -50.8f, -1753.5f, 33.97f);
        Add("Market", BlipSprite.HeistStore, 1697.0f, 4923.0f, 45.63f);
        Add("Market", BlipSprite.HeistStore, 1159.6f, -326.74f, 69.22f);
        Add("Market", BlipSprite.HeistStore, -1487.0f, -379.0f, 43.78f);
        Add("Market", BlipSprite.HeistStore, 544.0f, 2673.0f, 45.9f);
        Add("Market", BlipSprite.HeistStore, -3243.0f, 1004.0f, 16.39f);
        Add("Market", BlipSprite.HeistStore, 376.45f, 322.72f, 103.44f);
        Add("Market", BlipSprite.HeistStore, -705.0f, -913.0f, 23.77f);
        Add("Market", BlipSprite.HeistStore, 1963.0f, 3744.0f, 37.97f);
        Add("Market", BlipSprite.HeistStore, 29.1f, -1349.54f, 35.46f);
        Add("Market", BlipSprite.HeistStore, 1141.88f, -980.81f, 46.2f);
        Add("Market", BlipSprite.HeistStore, -2973.82f, 390.93f, 20.01f);
        Add("Market", BlipSprite.HeistStore, -3038.14f, 589.64f, 7.82f);
        Add("Market", BlipSprite.HeistStore, -1822.0f, 788.09f, 142.7f);
        Add("Market", BlipSprite.HeistStore, 2559.65f, 385.3f, 115.11f);
        Add("Market", BlipSprite.HeistStore, 1166.62f, 2703.37f, 42.75f);
        Add("Market", BlipSprite.HeistStore, 2682.09f, 3282.3f, 60.69f);
        Add("Market", BlipSprite.HeistStore, 1730.93f, 6411.21f, 39.11f);

        // Metro Stations
        Add("Metro Station", MetroStation, -825.84f, -112.67f, 27.96f);
        Add("Metro Station", MetroStation, 274.72f, -1204.29f, 38.9f);
        Add("Metro Station", MetroStation, -540.97f, -1280.31f, 26.9f);
        Add("Metro Station", MetroStation, -947.24f, -2339.23f, 4.51f);
        Add("Metro Station", MetroStation, -1040.81f, -2743.34f, 13.45f);
        Add("Metro Station", MetroStation, -245.46f, -335.18f, 29.48f);
        Add("Metro Station", MetroStation, -1369.87f, -527.97f, 29.82f);
        Add("Metro Station", MetroStation, -490.1f, -697.08f, 32.73f);
        Add("Metro Station", MetroStation, -215.27f, -1035.11f, 30.14f);
        Add("Metro Station", MetroStation, 119.46f, -1730.48f, 30.11f);

        // Government
        Add("FIB Headquarters", BlipSprite.Office, 166.05f, -766.2f, 32.71f);
        Add("IAA Headquarters", BlipSprite.Office, 104.51f, -614.05f, 44.89f);
        Add("NOOSE Headquarters", BlipSprite.Agency, 2535.24f, -383.8f, 92.99f);
        Add("Rockford Hills City Hall", BlipSprite.Office, -545.1f, -204.0f, 38.2f);

        // Restricted
        Add("Humane Labs and Research", BlipSprite.Meth, 3608.67f, 3765.51f, 30.06f);
        Add("Fort Zancudo Control Tower", BlipSprite.ControlTower, -2344.37f, 3267.5f, 32.81f);
        Add("Bolingbroke Penitentiary", BlipSprite.CustodyDropoff, 1854.31f, 2620.76f, 46.43f);
        Add("Merryweather Docks", BlipSprite.Marina, 486.42f, -3339.69f, 6.07f);

        // Mysteries
        Add("Altruist Camp", BlipSprite.Altruist, -1170.84f, 4926.65f, 224.3f);
        Add("Epsilon Center", BlipSprite.Epsilon, -695.03f, 82.96f, 55.86f);
        Add("Hippie Camp", BlipSprite.Camera, 2476.71f, 3789.65f, 41.23f);
        Add("Abandoned Mine", BlipSprite.Camera, -595.34f, 2086.01f, 131.41f);
        Add("Mount Gordo Ghost", BlipSprite.Ghost, 3059.62f, 5564.25f, 197.09f);
        Add("Stab City", BlipSprite.BikerClubhouse, 126.98f, 3714.42f, 46.83f);
        Add("Aircraft Graveyard", BlipSprite.Camera, 2395.1f, 3049.62f, 60.05f);

        // Sights
        Add("Galileo Observatory", BlipSprite.Camera, -438.8f, 1076.1f, 352.41f);
        Add("Vinewood Sign", BlipSprite.Camera, 711.36f, 1198.13f, 348.53f);
        Add("Mount Chiliad Summit", BlipSprite.Camera, 450.72f, 5566.61f, 806.18f);
        Add("El Gordo Lighthouse", BlipSprite.Camera, 3430.16f, 5174.2f, 41.28f);
        Add("Kortz Center", BlipSprite.Camera, -2243.81f, 264.05f, 174.62f);
        Add("Chumash Historic Family Pier", BlipSprite.Marina, -3426.68f, 967.74f, 8.35f);
        Add("Paleto Bay Pier", BlipSprite.Marina, -275.52f, 6635.84f, 7.43f);
        Add("Del Perro Pier", BlipSprite.Marina, -1850.13f, -1231.75f, 13.02f);
        Add("Marlowe Vineyards", BlipSprite.Camera, -1868.97f, 2095.67f, 139.12f);
        Add("Calafia Train Bridge", BlipSprite.Camera, -517.87f, 4425.28f, 89.8f);
        Add("Richman Mansion", Mansion, -1475.23f, 167.09f, 55.84f);
        Add("University of San Andreas", BlipSprite.Camera, -1696.87f, 142.75f, 64.37f);
        Add("Mount Gordo Summit", BlipSprite.Camera, 2877.63f, 5911.08f, 369.62f);

        // Industry
        Add("Palmer-Taylor Power Station", BlipSprite.Warehouse, 2697.52f, 1557.16f, 25.89f);
        Add("Land Act Dam", BlipSprite.Warehouse, 1660.37f, -12.01f, 170.02f);
        Add("Davis Quartz Quarry", BlipSprite.Warehouse, 2954.2f, 2783.41f, 41.0f);
        Add("Paleto Forest Sawmill", BlipSprite.Warehouse, -582.02f, 5255.94f, 70.39f);
        Add("Satellite Dishes", BlipSprite.SignalJammer, 2062.12f, 2942.06f, 47.43f);

        // Aviation
        Add("Los Santos International Airport", BlipSprite.Hangar, -1038.24f, -2677.04f, 14.17f);
        Add("Sandy Shores Airfield", BlipSprite.Hangar, 1735.0f, 3290.0f, 41.2f);
        Add("McKenzie Field", BlipSprite.Hangar, 2130.0f, 4780.0f, 41.0f);
        Add("Puerto Del Sol Helipad", BlipSprite.Helipad, -745.0f, -1468.0f, 5.0f);

        // Finance
        Add("Pacific Standard Bank", BlipSprite.Business, 231.22f, 214.95f, 106.18f);
        Add("Blaine County Savings Bank", BlipSprite.Business, -109.3f, 6464.04f, 31.63f);
        Add("Maze Bank Tower", BlipSprite.Office, -75.02f, -818.22f, 326.18f);
        Add("Union Depository", BlipSprite.Business, -19.92f, -707.33f, 32.89f);

        // Entertainment
        Add("Vinewood Bowl", BlipSprite.Music, 686.25f, 577.95f, 130.46f);
        Add("Sisyphus Theater", BlipSprite.Music, 205.32f, 1167.38f, 227.0f);
        Add("Richards Majestic Studios", BlipSprite.MovieTheater, -1027.12f, -486.69f, 37.14f);
        Add("Diamond Casino", BlipSprite.Casino, 925.33f, 46.15f, 80.91f);
        Add("Maze Bank Arena", BlipSprite.Cup, -214.28f, -1950.53f, 27.82f);
        Add("Rebel Radio", BlipSprite.ControlTower, 736.15f, 2583.14f, 79.63f);
        Add("Vespucci Skatepark", BlipSprite.Camera, -1374.88f, -1398.84f, 6.14f);
    }
}
