public enum CarColor
{
    Blue,
    Green,
    Red,
    White,
    Yellow,
    Pink,
    Purple,
    Brown
}

public enum CarType
{
    Sedan,
    Bus,
    Minivan
}

public enum ParkingState
{
    Empty,
    InUse,
    Locked
}

public enum CarState
{
    Idle,
    Dragging,
    MovingOut,
    Leaving
}

[System.Serializable]
public struct CarData
{
    public CarColor color;
    public CarType type;
}
