using System.Text;
using System.Text.Json;
using XProtocol;

namespace CoupGame.Shared
{
    public static class MessageTransport
    {
        private const byte JsonFieldId = 1;
        private const int MaxPacketSize = 1000000;

        public static async Task SendAsync(Stream stream, string json)
        {
            string typeName = GetMessageType(json);
            XPacketType type;
            if (Enum.TryParse<XPacketType>(typeName, out type) == false)
            {
                throw new InvalidDataException("Неизвестный тип сообщения: " + typeName);
            }

            XPacket packet = XPacket.Create(type);
            packet.SetValueRaw(JsonFieldId, Encoding.UTF8.GetBytes(json));


            

            byte[] data = packet.Encrypt().ToPacket();






            byte[] buffer = new byte[4 + data.Length];
            Buffer.BlockCopy(BitConverter.GetBytes(data.Length), 0, buffer, 0, 4);
            Buffer.BlockCopy(data, 0, buffer, 4, data.Length);

            await stream.WriteAsync(buffer, 0, buffer.Length);
            await stream.FlushAsync();
        }

        public static async Task<string?> ReadAsync(Stream stream)
        {
            byte[]? lengthBytes = await ReadExactAsync(stream, 4);
            if (lengthBytes == null) return null;

            int length = BitConverter.ToInt32(lengthBytes, 0);
            if (length <= 0 || length > MaxPacketSize)
            {
                throw new InvalidDataException("Неверная длина пакета.");
            }

            byte[]? data = await ReadExactAsync(stream, length);
            if (data == null) return null;

            XPacket? packet = XPacket.Parse(data);
            if (packet == null)
            {
                throw new InvalidDataException("Не удалось разобрать пакет.");
            }

            if (XPacketTypeManager.GetTypeFromPacket(packet) == XPacketType.Unknown)
            {
                throw new InvalidDataException("Неизвестный тип пакета.");
            }

            if (packet.HasField(JsonFieldId) == false)
            {
                throw new InvalidDataException("В пакете нет данных сообщения.");
            }

            return Encoding.UTF8.GetString(packet.GetValueRaw(JsonFieldId));
        }

        private static async Task<byte[]?> ReadExactAsync(Stream stream, int count)
        {
            byte[] buffer = new byte[count];
            int read = 0;

            while (read < count)
            {
                int n = await stream.ReadAsync(buffer, read, count - read);

                if (n == 0) return null;

                read += n;
            }

            return buffer;
        }

        private static string GetMessageType(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.GetProperty("Type").GetString() ?? "";
        }
    }
}