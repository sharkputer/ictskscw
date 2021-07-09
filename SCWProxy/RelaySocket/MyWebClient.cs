using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net;
using System.Net.WebSockets;

namespace SCWProxy.RelaySocket
{
    public class MyWebClient : WebClient
    {
        public int TimeOut;

        protected override WebRequest GetWebRequest(Uri address)
        {
            WebRequest request = base.GetWebRequest(address);
            request.Timeout = this.TimeOut;

            return request;
        }
    }
}
