using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCWProxy.Model
{
    public enum AuthPriv
    {
        Super = 0,
        Admin = 1,
        Operater = 2,
        User = 3,
        Guest = 4,
    };

    public class AuthInfo
    {
        public string UserID { set; get; }
        public string UserPwd { set; get; }
        public string AuthToken { set; get; }
        public AuthPriv Priv { set; get; }
    }
}
