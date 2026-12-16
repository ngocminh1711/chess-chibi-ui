using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using ChibiRealms.App;
using ChibiRealms.Domain;
using ChibiRealms.Presentation.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChibiRealms.Tests
{
    public class RigReview
    {
        [UnityTest]
        public IEnumerator TC_FEAT_006_US1_01_BoardPoses()
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            using(var scene = new BoardSceneRenderer())
            {
                var board=new Board(false);
                void Sync()=>scene.Sync(board,false,-1,new HashSet<int>());
                Sync();
                yield return null;
                var pieces=(GameObject[])typeof(BoardSceneRenderer).GetField("pieces",flags).GetValue(scene);
                var camera=(Camera)typeof(BoardSceneRenderer).GetField("camera",flags).GetValue(scene);
                void Save(string label)
                {
                    camera.Render();
                    var rt=camera.targetTexture;
                    var old=RenderTexture.active;
                    RenderTexture.active=rt;
                    var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                    tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                    tex.Apply();
                    System.IO.File.WriteAllBytes("Builds/LivingReview/"+label+".rgb",tex.GetRawTextureData());
                    RenderTexture.active=old;
                    Object.Destroy(tex);
                }
                void Facing(bool reversed)
                {
                    pieces=(GameObject[])typeof(BoardSceneRenderer).GetField("pieces",flags).GetValue(scene);
                    int n=0;
                    for(int i=0;i<pieces.Length;i++)
                    {
                        if(!pieces[i])continue;
                        var p=board.At(i%board.Width,i/board.Width);
                        float expected=char.IsUpper(p)?1:-1;
                        if(reversed)expected*=-1;
                        Assert.AreEqual(expected,pieces[i].transform.TransformDirection(Vector3.back).z,.001f,p+" at "+i);
                        n++;
                    }
                    Debug.Log("FACING "+board.Eastern+" reversed="+reversed+" verified="+n);
                }
                Facing(false);
                Save("Board");
                scene.Sync(board,true,-1,new HashSet<int>());
                yield return null;
                Facing(true);
                Save("Reverse");
                Sync();
                yield return null;
                Facing(false);
                float originalSize=camera.orthographicSize;
                var originalPosition=camera.transform.position;
                var failures=new List<string>();
                foreach(var p in pieces.Where(x=>x!=null))
                {
                    var rig=p.GetComponent<ChessRig>();
                    var skin=p.GetComponentInChildren<SkinnedMeshRenderer>();
                    if(!rig || !skin){ failures.Add(p.name+" missing skin/rig");continue; }
                    foreach(string name in new[]{"idle","stride","attack","defeat"})
                    {
                        var clip=(AnimationClip)typeof(ChessRig).GetField(name,flags).GetValue(rig);
                        if(!clip){failures.Add(p.name+" missing "+name);continue;}
                        var anim=p.GetComponentInChildren<Animation>();
                        void Pose(float t)
                        {
                            if(name=="idle")clip.SampleAnimation(anim.gameObject,t*clip.length);
                            if(name=="stride")rig.Stride(t);
                            if(name=="attack")rig.Attack(t);
                            if(name=="defeat")rig.Defeat(t);
                        }
                        Pose(0);
                        var before=skin.bones.Select(x=>x.localRotation).ToArray();
                        Pose(name=="attack"?.55f:.28f);
                        var changed=skin.bones.Where((x,i)=>Quaternion.Angle(x.localRotation,before[i])>.2f).Select(x=>x.name).ToArray();
                        if(name=="idle")
                        {
                            Assert.AreEqual(3,skin.bones.Count(x=>x.name.StartsWith("Hem")),p.name);
                            Assert.IsTrue(changed.Any(x=>x.StartsWith("Hem")),p.name+" static hem");
                            if(p.name.EndsWith("queen")) Assert.IsTrue(changed.Contains("Locks"));
                        }
                        if(!changed.Contains("Head") || !changed.Any(x=>x.StartsWith("Arm"))) failures.Add(p.name+" "+name+" no pose");
                        Debug.Log("RIGREVIEW "+p.name+" "+clip.name+" "+string.Join(",",changed)+" bounds "+skin.bounds.size);
                        Pose(0);
                    }
                    rig.Attack(.55f);
                }
                Save("Attack");
                Assert.AreEqual(32,pieces.Count(x=>x!=null));
                Assert.IsEmpty(failures,string.Join(", ",failures));
                for(int frame=0;frame<168;frame++)
                {
                    int j=0;
                    foreach(var p in pieces.Where(x=>x!=null))
                    {
                        var idle=(AnimationClip)typeof(ChessRig).GetField("idle",flags).GetValue(p.GetComponent<ChessRig>());
                        idle.SampleAnimation(p.GetComponentInChildren<Animation>().gameObject,Mathf.Repeat(frame/30f+j++*.731f,idle.length));
                    }
                    Save("Idle"+frame.ToString("D3"));
                    yield return null;
                }
                foreach (var move in new[]{
                    new Move{from=new Square(4,1),to=new Square(4,3)},
                    new Move{from=new Square(3,6),to=new Square(3,4)},
                    new Move{from=new Square(4,3),to=new Square(3,4)}})
                {
                    bool capture=CaptureMoment.TryDescribe(board,move,out var moment);
                    Assert.IsTrue(board.Play(move));
                    if(capture)scene.PlayCapture(move,moment,CaptureEffectsMode.Full);
                    else scene.PlayMove(move,CaptureEffectsMode.Full);
                    Sync();
                    var initial=Time.unscaledTime;
                    bool saved=false;
                    while(scene.IsMovePlaying && Time.unscaledTime-initial<2)
                    {
                        yield return null;
                        scene.TickCapture();
                        if(!saved && Time.unscaledTime-initial>(capture?.68f:.16f))
                        {
                            if(capture)
                            {
                                Assert.IsTrue(scene.IsCapturePlaying);
                                Assert.AreEqual(2.6f,originalSize/camera.orthographicSize,.03f);
                            }
                            Save(capture?"Contact":"Stride");
                            saved=true;
                        }
                    }
                    Assert.IsTrue(saved);
                    Assert.IsFalse(scene.IsMovePlaying);
                    Assert.AreEqual(originalSize,camera.orthographicSize,.001f);
                    Assert.AreEqual(originalPosition,camera.transform.position);
                    Facing(false);
                }
                Assert.AreEqual('P',board.At(3,4));
                Save("After");
                int index=0;
                foreach(char actor in "PKQRBN")
                {
                    var shot=new Move{from=new Square(2,3),to=new Square(4,3)};
                    scene.PlayCapture(shot,new CaptureMoment(actor,'p',false,shot.to),CaptureEffectsMode.Full);
                    var fx=typeof(BoardSceneRenderer).GetField("capture",flags).GetValue(scene);
                    var started=fx.GetType().GetField("started",flags);
                    for(int frame=0;frame<35;frame++)
                    {
                        started.SetValue(fx,Time.unscaledTime-frame/30f);
                        scene.TickCapture();
                        if(frame==19)
                        {
                            var a=(GameObject)fx.GetType().GetField("attacker",flags).GetValue(fx);
                            var d=(GameObject)fx.GetType().GetField("defender",flags).GetValue(fx);
                            Assert.Less(Vector3.Dot(a.transform.forward,d.transform.forward),-.95f);
                        }
                        Save("Clip"+(index++).ToString("D3"));
                        yield return null;
                    }
                    scene.CancelCapture();
                }
                scene.ZoomAt(1.8f,new Vector2(.4f,.4f));
                var zoomed=camera.transform.position;
                foreach(char role in "KQRBNP")
                {
                    var move=new Move{from=new Square(2,3),to=new Square(4,3)};
                    var moment=new CaptureMoment(role,'p',false,move.to);
                    scene.PlayCapture(move,moment,CaptureEffectsMode.Full);
                    var start=Time.unscaledTime;
                    bool saved=false;
                    while(scene.IsCapturePlaying && Time.unscaledTime-start<2)
                    {
                        yield return null;
                        scene.TickCapture();
                        if(!saved && Time.unscaledTime-start>.65f)
                        {
                            Save("Pose"+role);
                            saved=true;
                        }
                    }
                    Assert.IsTrue(saved);
                    Assert.AreEqual(zoomed,camera.transform.position);
                    Assert.AreEqual(1.8f,originalSize/camera.orthographicSize,.01f);
                }
                board=new Board(true);
                Sync();
                yield return null;
                Facing(false);
                Save("Xiangqi");
                scene.Sync(board,true,-1,new HashSet<int>());
                yield return null;
                Facing(true);
            }
        }
    }
}
