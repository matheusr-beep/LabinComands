using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using System.Drawing;

namespace LabMaster
{
    public partial class MainForm
    {
        string AskSecret(string title)
        {
            using(var dlg=new Form{Text=title,Width=460,Height=184,StartPosition=FormStartPosition.CenterParent,
                BackColor=Palette.Surface,ForeColor=Palette.Text,FormBorderStyle=FormBorderStyle.FixedDialog,
                MinimizeBox=false,MaximizeBox=false})
            {
                var input=new TextBox{Left=18,Top=40,Width=400,UseSystemPasswordChar=true,
                    BackColor=Palette.Raised,ForeColor=Palette.Text};
                var label=new Label{Text="Senha para proteger a identidade de atualização",Left=18,Top=13,
                    Width=400,Height=23,ForeColor=Palette.Text};
                var ok=Button("Confirmar",(s,e)=>{dlg.DialogResult=DialogResult.OK;dlg.Close();},true);
                ok.Left=290;ok.Top=80;ok.Width=128;
                dlg.Controls.Add(label);dlg.Controls.Add(input);dlg.Controls.Add(ok);
                dlg.AcceptButton=ok;
                return dlg.ShowDialog(this)==DialogResult.OK?input.Text:null;
            }
        }
        void BackupUpdateSigner()
        {
            try
            {
                string password=AskSecret("Backup da identidade de atualização");
                if(password==null)return;
                if(password.Length<12){UiMessage.Show("Use uma senha forte de pelo menos 12 caracteres.");return;}
                string repeat=AskSecret("Confirme a senha de backup");
                if(password!=repeat){UiMessage.Show("As senhas são diferentes.");return;}
                byte[] plain=Encoding.UTF8.GetBytes(ReadSignerPrivateXml());
                using(var picker=new SaveFileDialog{Title="Salvar identidade de atualização (backup criptografado)",
                    Filter="Identidade de atualização (*.labupdkey)|*.labupdkey",FileName="LabComandos-Identidade.labupdkey"})
                {
                    if(picker.ShowDialog(this)!=DialogResult.OK)return;
                    byte[] salt=new byte[16],iv=new byte[16];
                    using(var rng=RandomNumberGenerator.Create()){rng.GetBytes(salt);rng.GetBytes(iv);}
                    using(var derivation=new Rfc2898DeriveBytes(password,salt,120000))
                    {
                        byte[] material=derivation.GetBytes(64);
                        using(var aes=new AesManaged{KeySize=256,BlockSize=128,Mode=CipherMode.CBC,Padding=PaddingMode.PKCS7,
                            Key=material.Take(32).ToArray(),IV=iv})
                        using(var transform=aes.CreateEncryptor())
                        {
                            byte[] encrypted=transform.TransformFinalBlock(plain,0,plain.Length);
                            byte[] payload=Encoding.ASCII.GetBytes("LCUPK1").Concat(salt).Concat(iv).Concat(encrypted).ToArray();
                            using(var mac=new HMACSHA256(material.Skip(32).Take(32).ToArray()))
                                File.WriteAllBytes(picker.FileName,payload.Concat(mac.ComputeHash(payload)).ToArray());
                        }
                        Array.Clear(material,0,material.Length);
                    }
                    UiMessage.Show("Backup criptografado criado. Guarde-o e guarde a senha em um local seguro e separado.");
                }
            }
            catch(Exception ex){UiMessage.Show(ex.Message,"Backup da identidade",MessageBoxButtons.OK,MessageBoxIcon.Error);}
        }
        void RestoreUpdateSigner()
        {
            using(var picker=new OpenFileDialog{Title="Restaurar identidade de atualização",
                Filter="Identidade de atualização (*.labupdkey)|*.labupdkey",CheckFileExists=true})
            {
                if(picker.ShowDialog(this)!=DialogResult.OK)return;
                string password=AskSecret("Senha do backup de atualização");
                if(password==null)return;
                try
                {
                    byte[] file=File.ReadAllBytes(picker.FileName);
                    if(file.Length<6+16+16+32 || file.Length>100000 ||
                        Encoding.ASCII.GetString(file,0,6)!="LCUPK1")throw new InvalidDataException("Arquivo de backup inválido.");
                    byte[] salt=file.Skip(6).Take(16).ToArray();
                    byte[] iv=file.Skip(22).Take(16).ToArray();
                    byte[] data=file.Take(file.Length-32).ToArray();
                    byte[] signature=file.Skip(file.Length-32).ToArray();
                    string recovered;
                    using(var derivation=new Rfc2898DeriveBytes(password,salt,120000))
                    {
                        byte[] material=derivation.GetBytes(64);
                        using(var h=new HMACSHA256(material.Skip(32).Take(32).ToArray()))
                        {
                            byte[] computed=h.ComputeHash(data);int diff=0;
                            for(int i=0;i<32;i++)diff|=computed[i]^signature[i];
                            if(diff!=0)throw new InvalidDataException("Senha incorreta ou backup alterado.");
                        }
                        using(var aes=new AesManaged{KeySize=256,BlockSize=128,Mode=CipherMode.CBC,Padding=PaddingMode.PKCS7,
                            Key=material.Take(32).ToArray(),IV=iv})
                        using(var transform=aes.CreateDecryptor())
                            recovered=Encoding.UTF8.GetString(transform.TransformFinalBlock(data,38,data.Length-38));
                        Array.Clear(material,0,material.Length);
                    }
                    using(var rsa=new RSACryptoServiceProvider(2048)){rsa.PersistKeyInCsp=false;rsa.FromXmlString(recovered);}
                    if(File.Exists(PrivateSignerPath))
                    {
                        if(ReadSignerPrivateXml()!=recovered)
                            throw new InvalidOperationException("Já existe outra identidade neste Master. Restaurar uma identidade diferente impediria atualizar os Clientes vinculados à original.");
                        UiMessage.Show("Este Master já possui a mesma identidade.");return;
                    }
                    File.WriteAllBytes(PrivateSignerPath,ProtectedData.Protect(Encoding.UTF8.GetBytes(recovered),
                        Encoding.UTF8.GetBytes("LabComandos-UpdateSigner-v1"),DataProtectionScope.CurrentUser));
                    UiMessage.Show("Identidade restaurada. As atualizações continuarão aceitas pelos Clientes originalmente vinculados a ela.");
                }
                catch(Exception ex){UiMessage.Show(ex.Message,"Restaurar identidade",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            }
        }
    }
}
