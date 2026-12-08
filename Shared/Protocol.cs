using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
namespace LabComandos {
 public class Packet { public string Action {get;set;} public string Argument {get;set;} public string Nonce {get;set;} public long Timestamp {get;set;} public string Signature {get;set;} }
 public class BrowserRequest { public string Url {get;set;} public bool Incognito {get;set;} public bool Maximized {get;set;} public bool NewWindow {get;set;} public bool SeparateProfile {get;set;} }
 public class InstalledProgram { public string DisplayName {get;set;} public string Version {get;set;} public string Publisher {get;set;} public string Hive {get;set;} public string View {get;set;} public string SubKey {get;set;} public bool QuietAvailable {get;set;} }
 public class UninstallProgramRequest { public string Hive {get;set;} public string View {get;set;} public string SubKey {get;set;} }
 public class Response { public string Data {get;set;} public bool Ok {get;set;} public string Message {get;set;} public string Computer {get;set;} public string ClientId {get;set;} public string UserName {get;set;} public string ClientVersion {get;set;} public string UpdaterVersion {get;set;} public string UpdateStatus {get;set;} public string ErrorCode {get;set;} public string ScreenImageBase64 {get;set;} public int ScreenWidth {get;set;} public int ScreenHeight {get;set;} public long ClientUtcSeconds {get;set;} public long ClockDifferenceSeconds {get;set;} public string DesktopName {get;set;} public string DesktopStatus {get;set;} public bool SecureDesktopDetected {get;set;} public bool ScreenLocked {get;set;} }
 // A diferença de horário só pode ser relatada depois que o HMAC estiver correto.
 public enum AuthenticationResult { Valid, Invalid, ClockSkew }
 public static partial class Protocol {
  public const int Port=45980;
  public const int AdminPort=45981;
  // Wi-Fi congestionado e economia de energia podem atrasar o handshake TCP.
  // 1,5 s reduz falsos timeouts sem alongar excessivamente as operações em lote.
  public const int ConnectTimeoutMilliseconds=1500;
  public static string DeriveClientKey(string masterSecret) { using(var h=new HMACSHA256(Encoding.UTF8.GetBytes(masterSecret??""))) return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes("LabComandos/Client/v2"))); }
  static byte[] RemoteTextKey(string clientKey) { using(var sha=SHA256.Create()) return sha.ComputeHash(Encoding.UTF8.GetBytes((clientKey??"")+"\nLabComandos/RemoteInputText/v1")); }
  public static string EncryptRemoteInputText(string text,string masterSecret) {
   byte[] iv=new byte[16];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(iv);
   using(var aes=Aes.Create()){aes.Key=RemoteTextKey(DeriveClientKey(masterSecret));aes.IV=iv;aes.Mode=CipherMode.CBC;aes.Padding=PaddingMode.PKCS7;using(var ms=new MemoryStream()){ms.Write(iv,0,iv.Length);using(var cs=new CryptoStream(ms,aes.CreateEncryptor(),CryptoStreamMode.Write)){byte[] data=Encoding.UTF8.GetBytes(text??"");cs.Write(data,0,data.Length);cs.FlushFinalBlock();}return Convert.ToBase64String(ms.ToArray());}}
  }
  public static string DecryptRemoteInputText(string encrypted,string clientKey) {
   byte[] all=Convert.FromBase64String(encrypted??"");if(all.Length<32||all.Length%16!=0)throw new CryptographicException("Texto remoto criptografado inválido.");
   byte[] iv=new byte[16],cipher=new byte[all.Length-16];Buffer.BlockCopy(all,0,iv,0,16);Buffer.BlockCopy(all,16,cipher,0,cipher.Length);
   using(var aes=Aes.Create()){aes.Key=RemoteTextKey(clientKey);aes.IV=iv;aes.Mode=CipherMode.CBC;aes.Padding=PaddingMode.PKCS7;using(var input=new MemoryStream(cipher))using(var cs=new CryptoStream(input,aes.CreateDecryptor(),CryptoStreamMode.Read))using(var output=new MemoryStream()){cs.CopyTo(output);return Encoding.UTF8.GetString(output.ToArray());}}
  }
  public static string DeriveAdminKey(string masterSecret) { using(var h=new HMACSHA256(Encoding.UTF8.GetBytes(masterSecret??""))) return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes("LabComandos/AdminService/v1"))); }
  public static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
  public static string Sign(Packet p,string key) { var value=p.Action+"\n"+(p.Argument??"")+"\n"+p.Nonce+"\n"+p.Timestamp; using(var h=new HMACSHA256(Encoding.UTF8.GetBytes(key)))return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(value))); }
  public const int MaxClockDifferenceSeconds=60;
  public static AuthenticationResult VerifyAuthentication(Packet p,string key) {
    return VerifyAuthenticationAt(p,key,DateTimeOffset.UtcNow.ToUnixTimeSeconds());
  }
  // nowUtcSeconds injetável para testes reprodutíveis (sem mudar o relógio do PC).
  public static AuthenticationResult VerifyAuthenticationAt(Packet p,string key,long nowUtcSeconds) {
    if(p==null||string.IsNullOrWhiteSpace(key)||string.IsNullOrWhiteSpace(p.Action)||
       string.IsNullOrWhiteSpace(p.Nonce)||string.IsNullOrWhiteSpace(p.Signature)||
       p.Signature.Length>128||p.Nonce.Length>128)return AuthenticationResult.Invalid;
    byte[] actual;
    try {actual=Convert.FromBase64String(p.Signature);}catch(FormatException){return AuthenticationResult.Invalid;}
    byte[] expected=Convert.FromBase64String(Sign(p,key));
    if(actual.Length!=expected.Length)return AuthenticationResult.Invalid;
    int diff=0;for(int i=0;i<actual.Length;i++)diff|=actual[i]^expected[i];
    if(diff!=0)return AuthenticationResult.Invalid;
    // Assinatura correta: pode distinguir relógio de chave inválida.
    if(p.Timestamp<nowUtcSeconds-MaxClockDifferenceSeconds||
       p.Timestamp>nowUtcSeconds+MaxClockDifferenceSeconds)return AuthenticationResult.ClockSkew;
    return AuthenticationResult.Valid;
  }
  public static bool Verify(Packet p,string key) {return VerifyAuthentication(p,key)==AuthenticationResult.Valid;}
  public static Packet Make(string action,string arg,string masterSecret) {var p=new Packet{Action=action,Argument=arg??"",Nonce=Guid.NewGuid().ToString("N"),Timestamp=DateTimeOffset.UtcNow.ToUnixTimeSeconds()};p.Signature=Sign(p,DeriveClientKey(masterSecret));return p;}
  public static Packet MakeUsingClientKey(string action,string arg,string clientKey) {var p=new Packet{Action=action,Argument=arg??"",Nonce=Guid.NewGuid().ToString("N"),Timestamp=DateTimeOffset.UtcNow.ToUnixTimeSeconds()};p.Signature=Sign(p,clientKey);return p;}
  public static Packet MakeAdmin(string action,string arg,string masterSecret) {var p=new Packet{Action=action,Argument=arg??"",Nonce=Guid.NewGuid().ToString("N"),Timestamp=DateTimeOffset.UtcNow.ToUnixTimeSeconds()};p.Signature=Sign(p,DeriveAdminKey(masterSecret));return p;}
  public static Response SendAdmin(string ip,Packet packet) {using(var c=new TcpClient()){var ar=c.BeginConnect(ip,AdminPort,null,null);if(!ar.AsyncWaitHandle.WaitOne(3000)){c.Close();throw new IOException("Serviço administrativo sem resposta (porta 45981)");}c.EndConnect(ar);c.ReceiveTimeout=180000;c.SendTimeout=10000;using(var stream=c.GetStream())using(var wr=new StreamWriter(stream,new UTF8Encoding(false),1024,true){AutoFlush=true})using(var rd=new StreamReader(stream,Encoding.UTF8,false,1024,true)){wr.WriteLine(Json.Serialize(packet));return Json.Deserialize<Response>(rd.ReadLine()??"{}");}}}
  public static Response Send(string ip,Packet packet) {using(var c=new TcpClient()){var ar=c.BeginConnect(ip,Port,null,null);if(!ar.AsyncWaitHandle.WaitOne(ConnectTimeoutMilliseconds)){c.Close();throw new IOException("Tempo esgotado ao conectar ("+ConnectTimeoutMilliseconds+" ms)");}c.EndConnect(ar);c.ReceiveTimeout=(packet.Action=="cmd"||packet.Action=="cmdadmin")?30000:packet.Action=="hardware"||packet.Action=="installedprograms"?20000:packet.Action=="copyshare"||packet.Action=="uninstallprogram"?180000:packet.Action=="screen"||packet.Action=="activitysnapshot"?20000:packet.Action=="ping"?5000:3500;c.SendTimeout=10000;using(var stream=c.GetStream())using(var wr=new StreamWriter(stream,new UTF8Encoding(false),1024,true){AutoFlush=true})using(var rd=new StreamReader(stream,Encoding.UTF8,false,1024,true)){wr.WriteLine(Json.Serialize(packet));return Json.Deserialize<Response>(rd.ReadLine()??"{}");}}}
 }
}
