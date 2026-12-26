using System;
using System.IO;
using System.Linq;
public static class Tests {
    static void Expect(bool v) { if(!v) throw new Exception("Test failed"); }
    static void Reject(Action f) {
        try { f(); } catch(InvalidDataException){return;} catch(IOException){return;}
        throw new Exception("Expected rejection");
    }
    public static void Main() {
        string folder=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string name=Path.Combine(folder,"test & data \u00E9.txt"), pass="synthetic password 42";
        foreach(int n in new int[]{0,1,524287,524288,1500003}) {
            var bytes=new byte[n]; new Random(n).NextBytes(bytes);
            string path=name+n;
            File.WriteAllBytes(path,bytes);
            string arc=Archive.ProcessFile(path,false,false,null);
            string restored=Archive.ProcessFile(arc,true,false,null);
            Expect(File.ReadAllBytes(restored).SequenceEqual(bytes));
            Reject(()=>Archive.ProcessFile(path,false,false,null));
        }
        // Synthetic RIFF fixture with two different temporal change densities.
        foreach(bool dense in new[]{false,true}) {
            const int plane=98304, stride=plane+8;
            var data=new byte[64+stride*32];
            BitConverter.GetBytes(1179011410).CopyTo(data,0);
            for(int f=0;f<32;f++){
                int at=56+f*stride;
                BitConverter.GetBytes(1650733104).CopyTo(data,at);
                BitConverter.GetBytes(plane).CopyTo(data,at+4);
                if(dense) for(int i=0;i<plane;i++)data[at+8+i]=(byte)f;
            }
            string raw=Path.Combine(folder,dense?"dense.avi":"sparse.avi");
            File.WriteAllBytes(raw,data);
            string packed=Archive.ProcessFile(raw,false,false,null);
            Expect(BitConverter.ToInt32(File.ReadAllBytes(packed),0)==(dense?877678413:860901197));
            Expect(File.ReadAllBytes(Archive.ProcessFile(packed,true,false,null)).SequenceEqual(data));
        }
        Console.WriteLine("PASS MOP3 and MOP4 desktop round trips");
        File.WriteAllText(name,String.Concat(Enumerable.Repeat("test data for MIWI Pack ",50000)));
        string locked=Archive.ProcessFile(name,false,true,pass);
        byte[] original=File.ReadAllBytes(locked);
        Reject(()=>Archive.ProcessFile(locked,true,true,"wrong password"));
        Expect(!File.Exists(locked+".restored"));
        foreach(int at in new int[]{0,8,24,42,original.Length-1}){
            var edit=(byte[])original.Clone(); edit[at]^=1;
            Reject(()=>Archive.Protect(edit,pass,true));
        }
        var clear=Archive.ProcessFile(locked,true,true,pass);
        Expect(File.ReadAllBytes(clear).SequenceEqual(File.ReadAllBytes(name)));
        var test=Archive.Protect(new byte[32],pass,false);
        Expect(!test.SequenceEqual(Archive.Protect(new byte[32],pass,false)));
        foreach(string path in Directory.GetFiles(folder)) File.Delete(path);
        Directory.Delete(folder);
        Console.WriteLine("PASS: file boundaries, duplicate outputs, password round trip, wrong password, five modifications and fresh salts.");
    }
}