using System;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;

internal static class Tickets {
    public const string Url = "https://tixcraft.com/ticket/area/27_megaport/24353";
    static readonly string[] Names = { "雙日聯票", "船鳴套票", "3/20 單日票", "3/21 單日票" };
    public static string Available(string report) {
        string[] states = report.Split(',');
        if (states.Length != 4) return "";
        var found = new List<string>();
        for (int i=0; i<4; ++i) {
            string s = states[i];
            if (s == "+") found.Add(Names[i]);
            else if (Regex.IsMatch(s, @"^[1-9][0-9]{0,5}\z")) found.Add(Names[i]+"（剩餘 "+s+" 張）");
            else if (s != "0" && s != "?") return "";
        }
        return String.Join("、",found);
    }
}

internal static class Gmail {
    static string B64(string s) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(s)); }
    static void Expect(TextReader input, int code) {
        for (int i=0;i<64;i++) {
            string line = input.ReadLine();
            if (line == null || line.Length < 3) throw new IOException("SMTP 連線中斷");
            int n;
            if (!Int32.TryParse(line.Substring(0,3),out n) || n != code)
                throw new IOException(n==535 || n==534 ? "請檢查帳號與應用程式密碼" : "Gmail SMTP 回應 "+n);
            if (line.Length == 3 || line[3] != '-') return;
        }
        throw new IOException("SMTP 回應格式錯誤");
    }
    internal static void StartTls(TextReader input, TextWriter output) {
        Expect(input,220);
        output.WriteLine("EHLO localhost"); Expect(input,250);
        output.WriteLine("STARTTLS"); Expect(input,220);
    }
    internal static void Exchange(TextReader input, TextWriter output, string user, string password, string report, string when) {
        if (!Regex.IsMatch(user,@"^[a-zA-Z0-9._+-]+@gmail\.com\z",RegexOptions.IgnoreCase))
            throw new ArgumentException("請輸入 Gmail 信箱");
        string found = Tickets.Available(report);
        output.WriteLine("EHLO localhost"); Expect(input,250);
        output.WriteLine("AUTH LOGIN"); Expect(input,334);
        output.WriteLine(B64(user)); Expect(input,334);
        output.WriteLine(B64(password)); Expect(input,235);
        if (found != "") {
            output.WriteLine("MAIL FROM:<"+user+">"); Expect(input,250);
            output.WriteLine("RCPT TO:<"+user+">"); Expect(input,250);
            output.WriteLine("DATA"); Expect(input,354);
            output.WriteLine("From: <"+user+">");
            output.WriteLine("To: <"+user+">");
            output.WriteLine("Date: "+DateTime.UtcNow.ToString("ddd, dd MMM yyyy HH:mm:ss +0000",System.Globalization.CultureInfo.InvariantCulture));
            output.WriteLine("Subject: =?UTF-8?B?"+B64("大港開唱 2027 有票了！")+"?=");
            output.WriteLine("MIME-Version: 1.0");
            output.WriteLine("Content-Type: text/plain; charset=utf-8");
            output.WriteLine("Content-Transfer-Encoding: base64");
            output.WriteLine();
            string body = "拓元一般預售票專區顯示可購買的票種\r\n"+found+"\r\n\r\n查詢時間（台灣）"+when+"\r\n"+Tickets.Url+"\r\n\r\n票況隨時可能變動，請自行前往購票。";
            output.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(body),Base64FormattingOptions.InsertLineBreaks));
            output.WriteLine("."); Expect(input,250);
        }
        try { output.WriteLine("QUIT"); } catch(IOException) {}
    }
    public static void Connect(string user, string password, string report, string when) {
        const string host="smtp.gmail.com";
        using(var client = new TcpClient()) {
            if (!client.ConnectAsync(host,587).Wait(12000)) throw new IOException("Gmail 連線逾時");
            client.ReceiveTimeout=15000; client.SendTimeout=15000;
            var tcp=client.GetStream();
            StartTls(new StreamReader(tcp,Encoding.ASCII),new StreamWriter(tcp,Encoding.ASCII){NewLine="\r\n",AutoFlush=true});
            using(var ssl=new SslStream(tcp,false)) {
                ssl.ReadTimeout=15000; ssl.WriteTimeout=15000;
                ssl.AuthenticateAsClient(host,null,System.Security.Authentication.SslProtocols.Tls12,true);
                var reader=new StreamReader(ssl,Encoding.ASCII);
                var writer=new StreamWriter(ssl,Encoding.ASCII){NewLine="\r\n", AutoFlush=true};
                if(user==null) {writer.WriteLine("EHLO localhost");Expect(reader,250);writer.WriteLine("QUIT");return;}
                Exchange(reader,writer,user,password,report,when);
            }
        }
    }
}
