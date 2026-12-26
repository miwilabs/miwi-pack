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