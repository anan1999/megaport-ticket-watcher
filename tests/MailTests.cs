using System;
using System.IO;
class MailTests {
  static void Main(){
    string ok="250-test\n250 ok\n334 user\n334 password\n235 accepted\n";
    var clear=new StringWriter();
    Gmail.StartTls(new StringReader("220 hello\n250-example\n250 STARTTLS\n220 OK\n"),clear);
    if(clear.ToString().Trim().Replace("\r","")!="EHLO localhost\nSTARTTLS")throw new Exception("plaintext");
    try{Gmail.StartTls(new StringReader("220 hello\n250 hello\n454 TLS not available\n"),clear);throw new Exception("unencrypted");}catch(IOException){}
    string[] reports={"","unknown","0,0,0,0","?,?,?,?","0,0,0,01","0,0,+,0","+,0,2,0"};
    for(int i=0;i<reports.Length;i++){
        var output=new StringWriter();
        Gmail.Exchange(new StringReader(ok+"250 ok\n250 ok\n354 go\n250 OK\n"),output,"example@gmail.com","mock",reports[i],"fixture");
        string text=output.ToString();
        if((i>=5)!=text.Contains("DATA\r\n") || (i>=5)!=text.Contains("RCPT TO:<example@gmail.com>")) throw new Exception("mail gating");
        if(i>=5 && !System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(text.Split(new[]{"\r\n\r\n"},StringSplitOptions.None)[1].Split(new[]{"\r\n.\r\n"},StringSplitOptions.None)[0])).Contains("3/20 單日票"))throw new Exception("mail body");
    }
    var rejected=new StringWriter();
    try {Gmail.Exchange(new StringReader(ok.Replace("235","535")),rejected,"example@gmail.com","mock","+,0,0,0","fixture");throw new Exception("auth");} catch(IOException){}
    if(rejected.ToString().Contains("MAIL FROM"))throw new Exception("sent despite error");
    Console.WriteLine("10 offline SMTP scenarios OK");
  }
}
