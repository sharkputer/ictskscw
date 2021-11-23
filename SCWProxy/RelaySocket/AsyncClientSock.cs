using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace SCWProxy.RelaySocket
{
    public class AsyncClientSock
    {
        public delegate void OnConnectEventHandler(AsyncClientSock sender, bool connected);
        public event OnConnectEventHandler OnConnect;

        public delegate void OnSendEventHandler(AsyncClientSock sender, int bytesSent);
        public event OnSendEventHandler OnSend;

        public delegate void OnReceiveEventHandler(AsyncClientSock sender, Byte[] receiveData, int nLen);
        public event OnReceiveEventHandler OnReceive;

        public delegate void OnDisconnectEventHandler(AsyncClientSock sender);
        public event OnDisconnectEventHandler OnDisconnect;

        // The port number for the remote device
        protected int port = 1470;
        protected string tcpServerIP = string.Empty;
        protected Byte[] recvBuf;

        // The response from the remote device.
        protected string response = string.Empty;

        private const int MaxBufferSize = 4 * 1024 * 1024;

        // Client socket define
        Socket client = null;

        public bool Connected
        {
            get
            {
                if (client != null)
                {
                    return client.Connected;
                }

                return false;
            }
        }

        public AsyncClientSock(string serverIP, int nPort)
        {
            // Create a TCP/IP socket
            client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);

            tcpServerIP = serverIP;
            this.port = nPort;
            recvBuf = new Byte[MaxBufferSize];
        }

        public void Close()
        {
            if (client != null && client.Connected)
            {
                client.Shutdown(SocketShutdown.Both);
                client.Close();
                client = null;
            }

            if (OnDisconnect != null)
            {
                OnDisconnect(this);
            }
        }

        public void Connect(bool keepalive = false)
        {
            // Establish the remote endpoint for the socket
            // The Ip of the
            // remote device is "192.168.0.12" for test...
            IPEndPoint remoteEP = new IPEndPoint(IPAddress.Parse(tcpServerIP), port);

            client.Blocking = false;

            if(keepalive)
            {
                client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
            }

            // Connect to the remote endpoint
            client.BeginConnect(remoteEP, new AsyncCallback(ConnectCallback), client);
        }


        private void Receive(Socket client)
        {
            try
            {
                // Begin receiving the data from the remote device.
                client.BeginReceive(recvBuf, 0, recvBuf.Length, 0,
                    new AsyncCallback(ReceiveCallback), client);
            }
            catch (Exception e)
            {
                System.Diagnostics.Debug.WriteLine("Receive => " + e.ToString());
            }
        }

        private void ReceiveCallback(IAsyncResult ar)
        {
            try
            {
                // Retrieve the state object and the client socket 
                // from the asynchronous state object.
                Socket client = (Socket)ar.AsyncState;

                // Read data from the remote device.
                int bytesRead = client.EndReceive(ar);

                if (OnReceive != null)
                {
                    Byte[] byTmp = new Byte[bytesRead];
                    Buffer.BlockCopy(recvBuf, 0, byTmp, 0, bytesRead);
                    OnReceive(this, byTmp, bytesRead);
                }

                Receive(client);

            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }

        public void SendString(string data)
        {
            // Convert the string data to byte data using ASCII encoding.
            byte[] byteData = Encoding.UTF8.GetBytes(data);

            // Begin sending the data to the remote device.
            client.BeginSend(byteData, 0, byteData.Length, 0,
                new AsyncCallback(SendCallback), client);
        }

        public void SendData(byte[] byteData, int nLen)
        {
            try
            {
                // Begin sending the data to the remote device.
                client.BeginSend(byteData, 0, nLen, 0,
                    new AsyncCallback(SendCallback), client);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
                Close();
            }
        }

        private void SendCallback(IAsyncResult ar)
        {
            try
            {
                // Retrieve the socket from the state object.
                Socket client = (Socket)ar.AsyncState;

                // Complete sending the data to the remote device.
                int bytesSent = client.EndSend(ar);

                if (OnSend != null)
                {
                    OnSend(this, bytesSent);
                }

            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }

        public void ConnectCallback(IAsyncResult ar)
        {
            try
            {
                // Retrieve the socket from the state object
                Socket client = ar.AsyncState as Socket;

                // Complete the connection
                client.EndConnect(ar);


                if (Connected)
                    Receive(client);


                if (OnConnect != null)
                {
                    OnConnect(this, Connected);
                }

            }
            catch (SocketException se)
            {
                Console.WriteLine("ConnectCallback [SocketException] Error : {0} ", se.Message.ToString());
            }
            catch (Exception ex)
            {
                Console.Write("ConnectCallback [Exception] Error : {0} ", ex.Message.ToString());
            }
        }
    }
}
