using IctSkUtils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Telerik.Windows.Controls;
using log4net;
using SCWProxy.Model;
using IctSkCommon;
using MySql.Data.MySqlClient;
using IctSkCommon.Utils;

namespace SCWProxy
{
    public class LoginWinModel : Notifier
    {
  
        private static readonly ILog log = LogManager.GetLogger(typeof(LoginWinModel));

        private String _UserID;
        public String UserID
        {
            set { _UserID = value; OnPropertyChanged("UserID"); }
            get { return _UserID; }
        }

        private String _LoginMsg;
        public String LoginMsg
        {
            set { _LoginMsg = value; OnPropertyChanged("LoginMsg"); }
            get { return _LoginMsg; }
        }

        public AuthInfo UserInfo { set; get; }

        public RelayCommand<LoginWin> OkCommand { set; get; }
        public RelayCommand<LoginWin> CancelCommand { set; get; }

        public LoginWinModel()
        {
            LoginMsg = "ID / Password 를 입력해 주세요";
            OkCommand = new RelayCommand<LoginWin>(OnOK);
            CancelCommand = new RelayCommand<LoginWin>(OnCancel);
        }

        public AuthInfo IsLogin(String userID, String userPwd)
        {
            string strQuery = $"SELECT * FROM tb_user_info WHERE user_id='{userID}' AND user_pwd='{userPwd}'";

            String strCon = GlobalVariable.Instance.DBInfo.GetConnectString();

            AuthInfo authInfo = null;

            try
            {
                using (MySqlConnection conn = new MySqlConnection(strCon))
                {
                    conn.Open();

                    if (conn.State == System.Data.ConnectionState.Open)
                    {
                        MySqlCommand cmd = new MySqlCommand(strQuery, conn);
                        MySqlDataReader reader = cmd.ExecuteReader();

                        if (reader.Read())
                        {
                            authInfo = new AuthInfo();
                            authInfo.UserID = userID;
                            authInfo.UserPwd = userPwd;
                            authInfo.AuthToken = reader["auth_token"].ToString();
                            authInfo.Priv = (AuthPriv)reader["auth_no"].ToInt();
                        }

                        reader.Close();

                        conn.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                return null;
            }

            return authInfo;
        }

        public void OnOK(LoginWin loginWin)
        {
            String strPwd = loginWin.PwdBox.Password;

            // login
            AuthInfo authInfo = IsLogin(UserID, strPwd);
            // for test
            /*
            AuthInfo authInfo = new AuthInfo();
            authInfo.UserID = "admin";
            authInfo.UserName = "admin";
            authInfo.UserPwd = "********";
            authInfo.UserPriv = AuthType.Administrator;
            authInfo.AuthorityMaxChannel = 30;// obj["max_allocable_channel"].ToInt();
            */
            if (authInfo == null)
            {
                LoginMsg = "id 또는 password 가 잘못되었습니다. 다시 확인 해 주십시요";
                return;
            }

            UserInfo = authInfo;

            loginWin.DialogResult = true;

            loginWin.Close();
        }

        public void OnCancel(LoginWin loginWin)
        {
            loginWin.DialogResult = false;
            loginWin.Close();
        }
    }

    /// <summary>
    /// LoginWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class LoginWin : RadWindow
    {
        public LoginWinModel Model = new LoginWinModel();
        public LoginWin()
        {
            InitializeComponent();

            this.DataContext = Model;
        }
    }
}
