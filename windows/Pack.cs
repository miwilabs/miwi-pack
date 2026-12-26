// Modified for Prism 0.3.0. Original under Apache-2.0. Changes under PolyForm-Noncommercial-1.0.0.
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

[assembly:System.Reflection.AssemblyVersion("0.3.1.0")]
[assembly:System.Reflection.AssemblyProduct("MIWI Pack Prism")]

public static class Archive {
    const int Limit = 64000000;
    static readonly byte[] Magic = Encoding.ASCII.GetBytes("MOPX0001");
    static byte[] Slice(byte[] b, int i, int n) {
        var r = new byte[n]; Buffer.BlockCopy(b,i,r,0,n); return r;
    }
    // MOPX0001 | salt[16] | IV[16] | ciphertext | HMAC-SHA256[32]
    // Authenticate the entire header and ciphertext before attempting decryption.
    public static byte[] Protect(byte[] input, string pass, bool open) {
        if (String.IsNullOrEmpty(pass)) throw new ArgumentException("Enter the password.");
        if (open && (input.Length<88 || (input.Length-72)%16!=0 ||
            !Slice(input,0,8).SequenceEqual(Magic))) throw new InvalidDataException("Invalid protected archive.");
        byte[] salt = new byte[16];
        if (open) salt=Slice(input,8,16);
        else using(var random=RandomNumberGenerator.Create()) random.GetBytes(salt);
        using(var kdf=new Rfc2898DeriveBytes(pass,salt,600000,HashAlgorithmName.SHA256))
        using(var aes=Aes.Create()) {
            aes.Mode=CipherMode.CBC; aes.Padding=PaddingMode.PKCS7;
            var keys=kdf.GetBytes(64);
            try {
                aes.Key=Slice(keys,0,32);
                using(var mac=new HMACSHA256(Slice(keys,32,32))) {
                    if(open) {
                        int end=input.Length-32;
                        byte[] expect=mac.ComputeHash(input,0,end);
                        int diff=0;
                        for(int i=0;i<32;i++) diff |= expect[i]^input[end+i];
                        if(diff!=0) throw new InvalidDataException("Incorrect password or altered archive.");
                        aes.IV=Slice(input,24,16);
                        using(var dec=aes.CreateDecryptor()) return dec.TransformFinalBlock(input,40,end-40);
                    }
                    aes.GenerateIV();
                    using(var enc=aes.CreateEncryptor()) {
                        byte[] crypt=enc.TransformFinalBlock(input,0,input.Length);
                        var result=new byte[crypt.Length+72];
                        Magic.CopyTo(result,0); salt.CopyTo(result,8); aes.IV.CopyTo(result,24);
                        crypt.CopyTo(result,40);
                        mac.ComputeHash(result,0,result.Length-32).CopyTo(result,result.Length-32);
                        return result;
                    }
                }
            } finally { Array.Clear(keys,0,keys.Length); }
        }
    }
    static byte[] Run(byte[] input,bool unpack) {
        string dir=AppDomain.CurrentDomain.BaseDirectory;
        var info=new ProcessStartInfo(Path.Combine(dir,unpack?"Restore.exe":"Pulse.exe")){
            WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true};
        using(var p=Process.Start(info))
        using(var result=new MemoryStream()) {
            var writer=Task.Run(delegate {
                using(var stream=p.StandardInput.BaseStream) stream.Write(input,0,input.Length);
            });
            try {
                var buffer=new byte[65536]; int count;
                while((count=p.StandardOutput.BaseStream.Read(buffer,0,buffer.Length))>0) {
                    if(result.Length+count>Limit+224) throw new InvalidDataException("Unexpected output size.");
                    result.Write(buffer,0,count);
                }
                writer.GetAwaiter().GetResult(); p.WaitForExit();
                if(p.ExitCode!=0) throw new InvalidDataException("Codec rejected the file. Check the archive and available memory.");
                return result.ToArray();
            } finally { if(!p.HasExited) p.Kill(); }
        }
    }
    public static string ProcessFile(string file,bool restore,bool password,string pass) {
        file=Path.GetFullPath(file);
        string destination=file+(restore?".restored":password?".mopx":".mop");
        if(File.Exists(destination)) throw new IOException("Output already exists. Rename or move it first.");
        byte[] source;
        using(var f=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)) {
            if(f.Length>(restore?Limit+312:Limit)) throw new IOException("File exceeds the 64,000,000-byte source limit.");
            using(var reader=new BinaryReader(f)) source=reader.ReadBytes((int)f.Length);
        }
        if(restore) {
            if(password) source=Protect(source,pass,true);
            if(source.Length<32 || source.Length>Limit+224) throw new InvalidDataException("Invalid archive length.");
        }
        var output=Run(source,restore);
        if(!restore && password) output=Protect(output,pass,false);
        // Same-directory, no-replace rename. Never write decrypted content on failed authentication.
        string tmp=destination+"."+Guid.NewGuid().ToString("N")+".tmp";
        bool created=false;
        try {
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                created=true; f.Write(output,0,output.Length); f.Flush(true);
            }
            File.Move(tmp,destination); created=false;
        } finally { if(created) File.Delete(tmp); }
        return destination;
    }
}
class PackWindow : Form {
    TextBox pathBox=new TextBox(), secret=new TextBox(), repeat=new TextBox();
    Button go=new Button();
    ComboBox mode=new ComboBox();
    Label status=new Label(), prompt=new Label(), confirmation=new Label();
    Button browse=new Button();
    bool busy;
    void Place(Control item,int x,int y,int width,int height,string text) {
        item.SetBounds(x,y,width,height); item.Text=text; Controls.Add(item);
    }
    void RefreshFields() {
        bool restore=mode.SelectedIndex==2;
        bool ask=mode.SelectedIndex==1 || (restore && pathBox.Text.EndsWith(".mopx",StringComparison.OrdinalIgnoreCase));
        secret.Visible=prompt.Visible=ask; repeat.Visible=confirmation.Visible=ask&&!restore;
        go.Text=restore?"Restore file":"Compress file";
        status.Text=ask?"Keep your password safe. There is no recovery service.":"The original stays in place. Existing outputs are never replaced.";
    }
    public PackWindow(string[] args) {
        Text="MIWI Pack Prism"; Font=new Font("Segoe UI",10);
        AutoScaleMode=AutoScaleMode.Dpi; ClientSize=new Size(596,390); StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; BackColor=Color.White;
        var title=new Label(); title.Font=new Font("Segoe UI",19,FontStyle.Bold);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var badge=new PictureBox {Image=new Icon(Icon,48,48).ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(12,42,45)};
        Place(badge,30,12,48,48,"");
        title.ForeColor=Color.FromArgb(12,55,55);
        Place(title,88,14,475,44,"MIWI Pack Prism");
        AllowDrop=true;
        DragEnter+=(s,e)=>{
            var names=e.Data.GetData(DataFormats.FileDrop) as string[];
            e.Effect=!busy && names!=null && names.Length==1 && File.Exists(names[0]) ? DragDropEffects.Copy : DragDropEffects.None;
        };
        DragDrop+=(s,e)=>{
            var names=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(busy || names==null || names.Length!=1 || !File.Exists(names[0]))return;
            pathBox.Text=names[0];
            var ext=Path.GetExtension(names[0]).ToLowerInvariant();
            mode.SelectedIndex=ext==".mop" || ext==".mopx"?2:mode.SelectedIndex==1?1:0;
        };
        Place(new Label(),29,66,545,24,"Drop a file here    /    Offline    /    64 MB limit    /    Noncommercial edition");
        Place(pathBox,30,103,431,30,args.Length==2?args[1]:"");
        Place(browse,470,100,96,32,"Browse...");
        mode.DropDownStyle=ComboBoxStyle.DropDownList;
        mode.Items.AddRange(new string[]{"Compress","Compress with password","Restore"});
        Place(mode,30,147,535,32,"");
        Place(prompt,30,193,250,24,"Password"); Place(confirmation,303,193,260,24,"Confirm password");
        Place(secret,30,220,258,28,""); Place(repeat,303,220,262,28,"");
        secret.UseSystemPasswordChar=repeat.UseSystemPasswordChar=true;
        Place(status,30,263,535,45,"");
        Place(go,30,319,535,45,"");
        go.BackColor=Color.FromArgb(0,99,87); go.ForeColor=Color.White; go.FlatStyle=FlatStyle.Flat;
        mode.SelectedIndexChanged+=delegate {secret.Clear();repeat.Clear();RefreshFields();};
        pathBox.TextChanged+=delegate { RefreshFields(); };
        mode.SelectedIndex=args.Length==2&&args[0]=="restore"?2:args.Length==2&&args[0]=="protect"?1:0;
        browse.Click+=delegate {
            using(var dlg=new OpenFileDialog()) if(dlg.ShowDialog()==DialogResult.OK) {
                pathBox.Text=dlg.FileName;
                string ext=Path.GetExtension(dlg.FileName).ToLowerInvariant();
                if(ext==".mop"||ext==".mopx")mode.SelectedIndex=2;
                else if(mode.SelectedIndex==2)mode.SelectedIndex=0;
            }
        };
        FormClosing+=(s,e)=>{e.Cancel=busy;};
        go.Click+=Perform; AcceptButton=go;
    }
    async void Perform(object sender,EventArgs args) {
        string f=pathBox.Text, pw=secret.Text;
        bool restore=mode.SelectedIndex==2, protect=mode.SelectedIndex==1 ||
            (restore&&f.EndsWith(".mopx",StringComparison.OrdinalIgnoreCase));
        if(!File.Exists(f)){status.Text="Choose a file first.";return;}
        if(protect && !restore && (pw.Length<12 || pw!=repeat.Text)){
            status.Text="Use 12 or more characters and enter the same password twice.";return;
        }
        busy=true; Enabled=false; status.Text="Working locally...";
        try {
            string outFile=await Task.Run(()=>Archive.ProcessFile(f,restore,protect,pw));
            status.Text="Done. Saved beside the original.";
            MessageBox.Show(this,outFile,"Saved",MessageBoxButtons.OK,MessageBoxIcon.Information);
        } catch(Exception ex){status.Text=ex.Message;}
        finally{secret.Clear();repeat.Clear();busy=false;Enabled=true;}
    }
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles(); Application.Run(new PackWindow(args));
    }
}
