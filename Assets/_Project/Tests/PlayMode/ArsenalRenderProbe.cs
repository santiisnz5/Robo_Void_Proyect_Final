using System.Collections;
using System.IO;
using NUnit.Framework;
using RobotSurvivor.Prototype;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
public sealed class ArsenalRenderProbe
{
    private static string Output => Path.GetFullPath(Path.Combine(Application.dataPath,"..","TestResults"));
    [UnityTest] public IEnumerator RenderTwelveVoxelModules()
    {
        Directory.CreateDirectory(Output);
        yield return SceneManager.LoadSceneAsync("02_VoxelRoguelike");
        var session=Object.FindAnyObjectByType<GameSession>();
        float deadline=Time.realtimeSinceStartup+60;
        while (!session.Ready && Time.realtimeSinceStartup<deadline) yield return null;
        Assert.True(session.Ready,session.LoadingError);
        var p=session.Preferences;
        p.Configure(p.Master,p.Music,p.Effects,p.Sensitivity,false,false,false);session.ApplyPreferences();
        session.FollowCamera.enabled=false;
        var camera=session.FollowCamera.GetComponent<Camera>();
        Vector3 origin=new Vector3(300,0,0);
        camera.transform.position=origin+new Vector3(2.8f,2.3f,3.9f);
        camera.transform.LookAt(origin+new Vector3(0,.4f,.25f));
        camera.fieldOfView=32;camera.farClipPlane=30;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=VoxelPalette.Floor;
        RenderSettings.sun.transform.rotation=Quaternion.Euler(40,-35,0);RenderSettings.sun.intensity=1.7f;
        for(int i=0;i<12;i++)
        {
            var go=session.Art.Place("Preview",session.Art.weaponMounts[i],session.RuntimeRoot,origin);
            yield return null;yield return null;
            Capture(camera,Path.Combine(Output,"ArsenalModule"+i+".bmp"));
            yield return null;
            Assert.Greater(Capture(camera,Path.Combine(Output,"ArsenalModule"+i+".bmp")),1000,"Módulo sin geometría visible: "+i);
            Object.Destroy(go);
        }
        Time.timeScale=1;
    }
    private static int Capture(Camera camera,string path)
    {
        var rt=RenderTexture.GetTemporary(512,512,24,RenderTextureFormat.ARGB32);
        var previous=RenderTexture.active;
        var texture=new Texture2D(512,512,TextureFormat.RGB24,false);
        try
        {
            RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=rt});
            RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,512,512),0,0);texture.Apply();
            var pixels=texture.GetPixels32();int bytes=pixels.Length*3;
            int visible=0;var background=pixels[0];
            foreach(var c in pixels) if(Mathf.Abs(c.r-background.r)+Mathf.Abs(c.g-background.g)+Mathf.Abs(c.b-background.b)>60) visible++;
            using(var w=new BinaryWriter(File.Create(path)))
            {
                w.Write((ushort)0x4d42);w.Write(bytes+54);w.Write(0);w.Write(54);w.Write(40);w.Write(512);w.Write(512);
                w.Write((ushort)1);w.Write((ushort)24);w.Write(0);w.Write(bytes);w.Write(0);w.Write(0);w.Write(0);w.Write(0);
                foreach(var c in pixels){w.Write(c.b);w.Write(c.g);w.Write(c.r);}
            }
            return visible;
        }
        finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);Object.Destroy(texture);}
    }
}
