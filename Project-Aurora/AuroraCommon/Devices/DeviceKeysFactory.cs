namespace Common.Devices;

public static partial class DeviceKeysFactory
{
    private static readonly DeviceKeys[] ValuesInUnsignedOrder = CreateValuesInUnsignedOrder();

    /// <summary>Returns a copy of the key values in the same unsigned numeric order as Enum.GetValues.</summary>
    public static DeviceKeys[] GetValuesInUnsignedOrder() => (DeviceKeys[])ValuesInUnsignedOrder.Clone();

    private static DeviceKeys[] CreateValuesInUnsignedOrder()
    {
        var values = GetValues();
        Array.Sort(values, static (left, right) => unchecked((uint)left).CompareTo(unchecked((uint)right)));
        return values;
    }
}
