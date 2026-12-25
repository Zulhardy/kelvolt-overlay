namespace Wv2Overlay.Device
{
    public enum TransportResult { Ok, Busy, NoDevice, Failed, AccessDenied }

    /// <summary>One request/response exchange with the device: send a command byte, read a fixed-size reply.</summary>
    public interface ISensorTransport
    {
        TransportResult Transact(byte command, int responseSize, out byte[] response);

        /// <summary>The same for a device that may also send a shorter reply of one other size.</summary>
        TransportResult Transact(byte command, int responseSize, int orSize, out byte[] response) => Transact(command, responseSize, out response);
    }
}
