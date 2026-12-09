using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace FifineTools.Battery
{
    internal sealed class KeyLinkerBattery
    {
        private const ulong CompanionAddressMask = 0xFFFFF0FFFFFF;
        private const byte PowerRequest = 0x1d;
        private const byte NormalMode = 0x1e;
        private const byte PowerResponse = 0x19;
        private const byte RequestSerial = 1;

        private static readonly Guid ServiceId = new Guid("d7f010e0-660d-46e9-96c3-19c4148bdab5");
        private static readonly Guid RequestId = new Guid("d7f010e1-660d-46e9-96c3-19c4148bdab5");
        private static readonly Guid NotificationId = new Guid("d7f010e2-660d-46e9-96c3-19c4148bdab5");
        private static readonly byte[] PayloadMask = { 51, 99, 157, 121, 242, 219, 162, 26, 170, 33, 139, 232, 116, 211, 88 };
        private static readonly byte[] FrameMask = {
            161, 82, 213, 163, 245, 137, 246, 143, 240, 157, 72, 147, 234, 52, 49, 186, 195, 77, 198, 235,
            73, 96, 216, 163, 218, 42, 83, 141, 244, 97, 24, 191, 174, 215, 111, 81, 228, 160, 217, 146
        };

        private readonly Random nonces = new Random();
        private ulong controllerAddress;
        private ulong? companionAddress;

        internal async Task<BatteryReading?> ReadAsync(ulong address)
        {
            if (controllerAddress != address)
            {
                controllerAddress = address;
                companionAddress = null;
            }

            try
            {
                if (!companionAddress.HasValue) companionAddress = await FindCompanionAsync(address);
                if (companionAddress.HasValue)
                {
                    using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                    {
                        BatteryReading? reading = await ReadCompanionAsync(companionAddress.Value, timeout.Token);
                        if (reading.HasValue) return reading;
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (COMException) { }
            catch (UnauthorizedAccessException) { }
            companionAddress = null;
            return null;
        }

        private static async Task<ulong?> FindCompanionAsync(ulong address)
        {
            var found = new TaskCompletionSource<ulong>(TaskCreationOptions.RunContinuationsAsynchronously);
            var watcher = new BluetoothLEAdvertisementWatcher { ScanningMode = BluetoothLEScanningMode.Active };
            TypedEventHandler<BluetoothLEAdvertisementWatcher, BluetoothLEAdvertisementReceivedEventArgs> received =
                (sender, e) =>
                {
                    // The G70's game and configuration addresses share the vendor prefix and device suffix.
                    if ((e.BluetoothAddress & CompanionAddressMask) != (address & CompanionAddressMask)) return;
                    string name = e.Advertisement.LocalName ?? string.Empty;
                    if (name.StartsWith("KeyLinkerBLE", StringComparison.OrdinalIgnoreCase) ||
                        e.Advertisement.ServiceUuids.Contains(ServiceId))
                    {
                        found.TrySetResult(e.BluetoothAddress);
                    }
                };
            watcher.Received += received;
            try
            {
                watcher.Start();
                if (await Task.WhenAny(found.Task, Task.Delay(TimeSpan.FromSeconds(5))) == found.Task)
                {
                    return await found.Task;
                }
                return null;
            }
            finally
            {
                watcher.Received -= received;
                if (watcher.Status == BluetoothLEAdvertisementWatcherStatus.Started) watcher.Stop();
            }
        }

        private async Task<BatteryReading?> ReadCompanionAsync(ulong address, CancellationToken token)
        {
            using (var device = await WaitAsync(BluetoothLEDevice.FromBluetoothAddressAsync(address, BluetoothAddressType.Public), token))
            {
                if (device == null) return null;
                var services = await WaitAsync(device.GetGattServicesForUuidAsync(ServiceId, BluetoothCacheMode.Uncached), token);
                if (services.Status != GattCommunicationStatus.Success || services.Services.Count == 0) return null;

                using (var service = services.Services[0])
                {
                    var chars = await WaitAsync(service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached), token);
                    if (chars.Status != GattCommunicationStatus.Success) return null;
                    var request = chars.Characteristics.FirstOrDefault(c => c.Uuid == RequestId);
                    var notification = chars.Characteristics.FirstOrDefault(c => c.Uuid == NotificationId);
                    if (request == null || notification == null) return null;
                    return await ReadPowerAsync(request, notification, token);
                }
            }
        }

        private async Task<BatteryReading?> ReadPowerAsync(GattCharacteristic request, GattCharacteristic notification,
            CancellationToken token)
        {
            var response = new TaskCompletionSource<BatteryReading>(TaskCreationOptions.RunContinuationsAsynchronously);
            TypedEventHandler<GattCharacteristic, GattValueChangedEventArgs> received = (sender, e) =>
            {
                var value = e.CharacteristicValue;
                if (value.Length < 10 || value.Length > 20) return;
                var frame = new byte[value.Length];
                using (var reader = DataReader.FromBuffer(value)) reader.ReadBytes(frame);
                BatteryReading? reading = DecodePower(frame);
                if (reading.HasValue) response.TrySetResult(reading.Value);
            };
            bool subscribed = false;
            BatteryReading? result = null;
            notification.ValueChanged += received;
            try
            {
                subscribed = await WaitAsync(notification.WriteClientCharacteristicConfigurationDescriptorAsync(
                    GattClientCharacteristicConfigurationDescriptorValue.Notify), token) == GattCommunicationStatus.Success;
                if (subscribed && await WriteAsync(request, PowerRequest, RequestSerial, token) == GattCommunicationStatus.Success &&
                    await Task.WhenAny(response.Task, Task.Delay(TimeSpan.FromSeconds(2), token)) == response.Task)
                {
                    result = await response.Task;
                }
            }
            catch (OperationCanceledException) { }
            catch (COMException) { }
            catch (UnauthorizedAccessException) { }
            finally { notification.ValueChanged -= received; }

            if (subscribed)
            {
                // The power request can start diagnostic reports. Restore normal mode and release the subscription.
                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
                {
                    try
                    {
                        await WriteAsync(request, NormalMode, 0x82, timeout.Token);
                        await WaitAsync(notification.WriteClientCharacteristicConfigurationDescriptorAsync(
                            GattClientCharacteristicConfigurationDescriptorValue.None), timeout.Token);
                    }
                    catch (OperationCanceledException) { }
                    catch (COMException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            return result;
        }

        private async Task<GattCommunicationStatus> WriteAsync(GattCharacteristic characteristic, byte opcode, byte serial,
            CancellationToken token)
        {
            using (var writer = new DataWriter())
            {
                writer.WriteBytes(EncodePower(opcode, serial, (byte)nonces.Next(256)));
                return await WaitAsync(characteristic.WriteValueAsync(writer.DetachBuffer(), GattWriteOption.WriteWithResponse), token);
            }
        }

        private static async Task<T> WaitAsync<T>(IAsyncOperation<T> operation, CancellationToken token)
        {
            using (token.Register(operation.Cancel))
            {
                while (operation.Status == AsyncStatus.Started) await Task.Delay(40, token);
                token.ThrowIfCancellationRequested();
                return operation.GetResults();
            }
        }

        // KeyLinker frame format and reflected CRC-8. See the protocol reference in battery/README.md.
        private static byte[] EncodePower(byte opcode, byte serial, byte nonce)
        {
            byte[] frame = { opcode, 8, serial, nonce, 2, 0xdf, 0xab, 0 };
            frame[frame.Length - 1] = Checksum(frame);
            MaskFields(frame, serial, nonce);
            frame[2] = unchecked((byte)((serial - 173) ^ nonce));
            frame[3] = unchecked((byte)((nonce + 191) ^ 219));
            MaskFrame(frame, (frame[3] & 2) * 10);
            return frame;
        }

        private static BatteryReading? DecodePower(byte[] frame)
        {
            if (frame.Length < 10 || frame.Length > 20) return null;
            MaskFrame(frame, ((frame[3] ^ FrameMask[3]) & 2) * 10);
            byte nonce = unchecked((byte)((frame[3] ^ 219) - 191));
            byte serial = unchecked((byte)((frame[2] ^ nonce) + 173));
            if (serial != RequestSerial) return null;
            frame[2] = serial;
            frame[3] = nonce;
            MaskFields(frame, serial, nonce);
            if (frame[0] != PowerResponse || frame[1] != frame.Length || frame[4] < 4 || frame[4] > frame.Length - 6 ||
                frame[5] != 0xdf || frame[6] != 0xaa || frame[frame.Length - 1] != Checksum(frame)) return null;

            byte status = frame[8];
            BatteryLevel level = (status & 0x20) != 0 ? BatteryLevel.TwoBars :
                (status & 0x40) != 0 ? BatteryLevel.ThreeBars :
                (status & 0x80) != 0 ? BatteryLevel.FourBars : BatteryLevel.OneBar;
            return new BatteryReading(level, (status & 0x10) != 0);
        }

        private static void MaskFields(byte[] frame, byte serial, byte nonce)
        {
            int sum = serial + nonce;
            frame[0] ^= unchecked((byte)(sum - 154));
            frame[1] ^= unchecked((byte)(sum + 155));
            for (int i = 4; i < frame.Length - 1; i++) frame[i] ^= unchecked((byte)(sum - PayloadMask[i - 4]));
        }

        private static void MaskFrame(byte[] frame, int offset)
        {
            for (int i = 0; i < frame.Length; i++) frame[i] ^= FrameMask[offset + i];
        }

        private static byte Checksum(byte[] frame)
        {
            int crc = 0;
            for (int i = 0; i < frame.Length - 1; i++)
            {
                crc ^= frame[i];
                for (int bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xeb : 0);
            }
            return (byte)crc;
        }
    }
}
