public static class GameConfig
{
    public static int GetCarCapacity(CarType type)
    {
        switch (type)
        {
            case CarType.Sedan: return 6;
            case CarType.Minivan: return 4;
            case CarType.Bus: return 10;
            default: return 4;
        }
    }

    public const int MaxParkingSpots = 8;
    public const int DefaultParkingSpots = 4;
}
