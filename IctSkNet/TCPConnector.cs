using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace IctSkNet
{

	// Endpoint정보를 받아서 서버에 접속한다.
	// 접속하려는 서버 하나당 인스턴스 한개씩 생성하여 사용하면 된다.
	public class TCPConnector
	{

		const int STATE_IDLE = 0;
		const int STATE_CONNECTED = 1;
		const int STATE_CLOSED = 2;

		int CurrentState = STATE_IDLE;

		int BufferSize = 1024;
		byte[] TmpBuffer = null;

		// 원격지 서버와의 연결을 위한 소켓.
		Socket ClientSocket;

		// callback
		public Action<bool> OnConnectedCallback = null;
		public Action<byte[], int , int> OnRecvCallback = null;
		public Action<bool> OnSendCallback = null;
		public Action<bool> OnDisconnectCallback = null;

		public void Connect(string ip, int port, bool isNoDelay = true, int bufferSize = 1024)
        {
			this.BufferSize = bufferSize;

			TmpBuffer = new byte[BufferSize];

			IPAddress address = GetIPAddress(ip);
			var endpoint = new IPEndPoint(address, port);

			Connect(endpoint, isNoDelay);
		}

		static IPAddress GetIPAddress(string input)
		{
			// IPAddress.Parse를 사용하여 IP 주소 분석 시도
			if (IPAddress.TryParse(input, out IPAddress address))
			{
				return address;
			}
			else
			{
				// Dns.GetHostAddresses를 사용하여 도메인 이름에서 IP 주소 조회 시도
				try
				{
					IPAddress[] addresses = Dns.GetHostAddresses(input);
					if (addresses.Length > 0)
					{
						return addresses[0];  // 첫 번째 IP 주소를 반환
					}
				}
				catch (Exception ex)
				{
					Console.WriteLine($"Error: {ex.Message}");
				}
			}

			return null;  // 유효한 IP 주소나 도메인이 아니면 null 반환
		}


		private void Connect(IPEndPoint remoteEndpoint, bool isNoDelay)
		{
			ClientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
			ClientSocket.NoDelay = isNoDelay;

			// 비동기 접속을 위한 event args.
			SocketAsyncEventArgs event_arg = new SocketAsyncEventArgs();
			event_arg.Completed += OnConnectCompleted;
			event_arg.RemoteEndPoint = remoteEndpoint;

			bool pending = ClientSocket.ConnectAsync(event_arg);
			if (pending == false)
			{
				OnConnectCompleted(null, event_arg);
			}
		}

		SocketAsyncEventArgs sendArgs;
		SocketAsyncEventArgs receiveArgs;
			
		public bool IsConnected 
		{
			get { return CurrentState == STATE_CONNECTED; }
		}

		void OnConnectCompleted(object sender, SocketAsyncEventArgs e)
		{
			
			if (e.SocketError == SocketError.Success)
			{
				CurrentState = STATE_CONNECTED;

				// 데이터 송신용 SocketAsyncEventArgs 객체
				sendArgs = new SocketAsyncEventArgs();
				sendArgs.Completed += OnSendCompleted;

				// 데이터 수신용 SocketAsyncEventArgs 객체
				receiveArgs = new SocketAsyncEventArgs();
				receiveArgs.SetBuffer(TmpBuffer, 0, BufferSize);
				receiveArgs.Completed += new EventHandler<SocketAsyncEventArgs>(OnRecvCompleted);

				// 데이터 수신 준비를 합니다.
				bool pending = ClientSocket.ReceiveAsync(receiveArgs);
				if (pending == false)
					OnRecvCompleted(null, receiveArgs);
			}
			else
			{
				//TODO: 로그로 남기기
				// failed.
				Console.WriteLine(string.Format("Failed to connect. {0}", e.SocketError));
			}

			if ( OnConnectedCallback  != null)
            {
				OnConnectedCallback((e.SocketError == SocketError.Success));
            }
		}

		public void OnRecvCompleted(object obj, SocketAsyncEventArgs args)
		{
			try
            {
				if (CurrentState == STATE_CONNECTED &&
				args.BytesTransferred > 0 &&
				args.SocketError == SocketError.Success)
				{
					if (OnRecvCallback != null)
					{
						OnRecvCallback(args.Buffer, args.Offset, args.BytesTransferred);
					}

					// 새로운 데이터 수신을 준비합니다.
					if(ClientSocket != null)
                    {
						bool pending = ClientSocket.ReceiveAsync(args);
						if (pending == false)
							OnRecvCompleted(null, args);
					}
				}
			}
			catch(Exception ex)
            {
				Console.WriteLine($"Error => {ex.Message}");
				Close();
				return;
			}
			
        }
        public void Send(byte[] buffer, int offset, int size)
        {
			try
            {
				if(CurrentState == STATE_CONNECTED)
                {
					sendArgs.SetBuffer(buffer, offset, size);
					ClientSocket.SendAsync(sendArgs);
				}
			}
			catch(Exception ex)
            {
				Console.WriteLine($"Error => {ex.Message}");
				return;
            }
		}

        public void SendMsg(string message)
		{
			if (message.Equals(string.Empty) == false)
			{
				byte[] buffer = System.Text.Encoding.UTF8.GetBytes(message);
				sendArgs.SetBuffer(buffer, 0, buffer.Length);
				ClientSocket.SendAsync(sendArgs);
			}
		}

		public void OnSendCompleted(object obj, SocketAsyncEventArgs args)
		{
			if (args.BytesTransferred > 0 && args.SocketError == SocketError.Success)
			{
				sendArgs.BufferList = null;
			}
		}

		public void Close()
        {
			if (CurrentState != STATE_CONNECTED)
			{
				OnDisconnectCallback(false);
				return;
			}

			CurrentState = STATE_CLOSED;

			ClientSocket.Close();
			ClientSocket = null;

			sendArgs = null;
			receiveArgs = null;

			if (OnDisconnectCallback != null)
			{
				OnDisconnectCallback(true);
			}

		}
	}

}