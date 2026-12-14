using ProtoBuf;
using System.Collections.Generic;

namespace Vintagestory.GameContent;


[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class UnregisterClothSystemPacket
{
    public required int[] ClothIds;
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class ClothSystemPacket
{
    public required ClothSystem[] ClothSystems;
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class ClothPointPacket
{
    public int ClothId;
    public int PointX;
    public int PointY;
    public required ClothPoint Point;
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class ClothLengthPacket
{
    public int ClothId;
    public double LengthChange;
}

[ProtoContract]
public enum EnumClothType
{
    Rope,
    Cloth
}

[ProtoContract]
public class PointList
{
    [ProtoMember(1)]
    public List<ClothPoint> Points = new List<ClothPoint>();
}

public interface IRopeRippedListener
{
    void OnRopeRipped(ClothSystem cs);
}

