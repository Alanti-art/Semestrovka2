using System;
using System.Collections.Generic;

namespace XProtocol
{
    public static class XPacketTypeManager
    {
        private static readonly Dictionary<XPacketType, Tuple<byte, byte>> TypeDictionary =
            new Dictionary<XPacketType, Tuple<byte, byte>>();

        static XPacketTypeManager()
        {
            RegisterType(XPacketType.Handshake, 9, 0);     

            RegisterType(XPacketType.Join, 1, 0);       
            RegisterType(XPacketType.Players, 1, 1);
            RegisterType(XPacketType.Error, 1, 2);

            RegisterType(XPacketType.StartGame, 2, 0);    
            RegisterType(XPacketType.Action, 2, 1);
            RegisterType(XPacketType.ChooseCard, 2, 2);

            RegisterType(XPacketType.GameState, 3, 0);   
            RegisterType(XPacketType.Event, 3, 1);
            RegisterType(XPacketType.GameOver, 3, 2);


            RegisterType(XPacketType.Challenge, 2, 3);
            RegisterType(XPacketType.Block, 2, 4);
            RegisterType(XPacketType.Pass, 2, 5);

        }

        public static void RegisterType(XPacketType type, byte btype, byte bsubtype)
        {
            if (TypeDictionary.ContainsKey(type))
            {
                throw new Exception($"Packet type {type:G} is already registered.");
            }

            TypeDictionary.Add(type, Tuple.Create(btype, bsubtype));
        }

        public static Tuple<byte, byte> GetType(XPacketType type)
        {
            if (!TypeDictionary.ContainsKey(type))
            {
                throw new Exception($"Packet type {type:G} is not registered.");
            }

            return TypeDictionary[type];
        }

        public static XPacketType GetTypeFromPacket(XPacket packet)
        {
            var type = packet.PacketType;
            var subtype = packet.PacketSubtype;

            foreach (var tuple in TypeDictionary)
            {
                var value = tuple.Value;

                if (value.Item1 == type && value.Item2 == subtype)
                {
                    return tuple.Key;
                }
            }

            return XPacketType.Unknown;
        }
    }
}
