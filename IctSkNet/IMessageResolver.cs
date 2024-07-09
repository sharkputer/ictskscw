using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace IctSkNet
{
    public interface IMessageResolver
    {
        void Init(int bufferSize);

        void OnReceive(byte[] buffer, int offset, int size);

        void OnConnect(Session session);

        void OnDisconnect();
        //void IncomingPacket(bool IsSystem, Packet packet);
    }
}
