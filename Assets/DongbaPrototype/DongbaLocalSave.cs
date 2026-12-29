using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace DongbaPrototype {
// Independent slots and a checked envelope. A damaged primary falls back to its
// last valid backup; loading never silently promotes an unsupported future schema.
public static class DongbaLocalSave {
    const int Schema=1;
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void ForestFlushSaves();
#endif
    static void PersistChanges(){
#if UNITY_WEBGL && !UNITY_EDITOR
        if(verificationDirectory==null)ForestFlushSaves();
#endif
    }
    [Serializable] sealed class Envelope { public int schema;public string slot,payload,sha256;public long savedUtcTicks; }
    public static string LastError {get;private set;}
    static string verificationDirectory;
    public static string DirectoryPath=>verificationDirectory??Path.Combine(Application.persistentDataPath,"forest-saves");
    public static IDisposable BeginVerificationScope(string directory){return new VerificationScope(directory);}
    sealed class VerificationScope:IDisposable {readonly string previous;public VerificationScope(string directory){previous=verificationDirectory;string full=Path.GetFullPath(directory);if(full==Path.GetFullPath(Path.Combine(Application.persistentDataPath,"forest-saves")))throw new ArgumentException("Verification must use an isolated directory");verificationDirectory=full;DongbaStorySave.Invalidate();}public void Dispose(){verificationDirectory=previous;DongbaStorySave.Invalidate();}}
    static string FilePath(string slot){if(slot!="story"&&slot!="sandbox"&&slot!="memories")throw new ArgumentException("Unknown save slot");return Path.Combine(DirectoryPath,slot+".json");}
    static string Digest(string value){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","");}
    static bool ReadEnvelope(string path,string slot,out Envelope value){
        value=null;if(!File.Exists(path))return false;
        try{
            var info=new FileInfo(path);if(info.Length<12||info.Length>32*1024*1024)throw new InvalidDataException("Save size is invalid");
            var item=JsonUtility.FromJson<Envelope>(File.ReadAllText(path,Encoding.UTF8));
            if(item==null||item.schema!=Schema||item.slot!=slot||string.IsNullOrEmpty(item.payload)||item.sha256!=Digest(item.payload))throw new InvalidDataException("Save version or checksum is invalid");
            value=item;return true;
        }catch(Exception e){LastError=e.Message;return false;}
    }
    static bool Read(string slot,out Envelope value){
        LastError=null;string path=FilePath(slot);
        if(ReadEnvelope(path,slot,out value))return true;
        if(ReadEnvelope(path+".bak",slot,out value)){LastError="Recovered the previous save backup.";return true;}
        return false;
    }
    public static bool Exists(string slot){return Read(slot,out _);}
    public static T Load<T>(string slot) where T:class {
        if(!Read(slot,out var data))return null;
        try{return JsonUtility.FromJson<T>(data.payload);}catch(Exception e){LastError=e.Message;return null;}
    }
    public static bool Save<T>(string slot,T data) where T:class {
        if(data==null)return false;
        string path=FilePath(slot),temporary=path+".tmp",backup=path+".bak";
        try{
            Directory.CreateDirectory(DirectoryPath);string payload=JsonUtility.ToJson(data);
            var envelope=new Envelope{schema=Schema,slot=slot,payload=payload,sha256=Digest(payload),savedUtcTicks=DateTime.UtcNow.Ticks};
            using(var stream=new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None)){
                byte[] bytes=Encoding.UTF8.GetBytes(JsonUtility.ToJson(envelope,true));stream.Write(bytes,0,bytes.Length);
#if UNITY_WEBGL && !UNITY_EDITOR
                stream.Flush();
#else
                stream.Flush(true);
#endif
            }
            if(File.Exists(path)){
                // Do not overwrite a healthy backup with a corrupted primary.
                if(!ReadEnvelope(path,slot,out _)){File.Delete(path);File.Move(temporary,path);}
                else {
#if UNITY_WEBGL && !UNITY_EDITOR
                    // The browser's virtual filesystem has no native File.Replace.
                    File.Copy(path,backup,true);
                    File.Delete(path);
                    File.Move(temporary,path);
#else
                    try{File.Replace(temporary,path,backup);}
                    catch(PlatformNotSupportedException){File.Copy(path,backup,true);File.Delete(path);File.Move(temporary,path);}
                    catch(IOException){File.Copy(path,backup,true);File.Delete(path);File.Move(temporary,path);}
#endif
                }
            }else File.Move(temporary,path);
            PersistChanges();
            LastError=null;return true;
        }catch(Exception e){LastError=e.Message;Debug.LogWarning("[ForestSave] "+slot+": "+e.Message);return false;}
    }
    public static bool Delete(string slot){
        try{string path=FilePath(slot);foreach(var suffix in new[]{"",".bak",".tmp"})if(File.Exists(path+suffix))File.Delete(path+suffix);PersistChanges();LastError=null;return true;}
        catch(Exception e){LastError=e.Message;Debug.LogWarning("[ForestSave] Cannot clear "+slot+": "+e.Message);return false;}
    }
    // Automated preview fixtures must never replace the player's normal progress.
    public static bool IsVerificationRun {
        get{if(verificationDirectory!=null)return false;foreach(string arg in Environment.GetCommandLineArgs())if(arg.StartsWith("--")&&(arg.EndsWith("-check")||arg.EndsWith("-preview")||arg.EndsWith("-capture")||arg.EndsWith("-test")))return true;return false;}
    }
}
}
