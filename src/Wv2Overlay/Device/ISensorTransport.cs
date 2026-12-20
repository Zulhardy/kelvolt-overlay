namespace Wv2Overlay.Device
{
    public enum TransportResult { Ok, Busy, NoDevice, Failed, AccessDenied }

    /// <summary>One request/response exchange with the device: send a command byte, read a fixed-size reply.</summary>
    public interface ISensorTransport
    {
        TransportResult Transact(byte command, int responseSize, out byte[] response);
    }
}
