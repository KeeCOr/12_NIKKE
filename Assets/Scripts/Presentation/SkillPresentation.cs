using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Scene-owned geometry, sound and banner. Never changes game time, colliders or camera framing.
public sealed class SkillPresentation : MonoBehaviour {
 public static SkillPresentation Instance {get;private set;}
 Material material;AudioSource sound;readonly Dictionary<int,AudioClip> clips=new Dictionary<int,AudioClip>();
 GameObject banner;Text title;Image portrait,accent;float bannerTime;
 void Awake(){Instance=this;material=new Material(Shader.Find("Sprites/Default"));sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.loop=false;sound.spatialBlend=0;CampaignWidgets.Canvas(gameObject,155);
  banner=CampaignWidgets.Box(transform,"UltimateBanner",15,120,715,50,CampaignWidgets.Panel).gameObject;
  accent=CampaignWidgets.Box(banner.transform,"Accent",0,0,5,50,CampaignWidgets.Gold);
  var portraitWindow=CampaignWidgets.Box(banner.transform,"PortraitWindow",10,3,58,44,CampaignWidgets.Panel);portraitWindow.gameObject.AddComponent<RectMask2D>();
  portrait=CampaignWidgets.Box(portraitWindow.transform,"Portrait",-9,-4,76,154,Color.white);portrait.preserveAspect=true;portrait.raycastTarget=false;
  title=CampaignWidgets.Text(banner.transform,"SkillName","",78,3,620,44,18,CampaignWidgets.Gold);
  foreach(var graphic in banner.GetComponentsInChildren<Graphic>())graphic.raycastTarget=false;
  banner.SetActive(false);
 }
 public void Begin(SkillCastCue cue){if(cue==null||cue.Owner==null)return;var go=new GameObject("CitySkill_"+cue.Index+(cue.Ultimate?"_Ultimate":"_Active"));go.transform.SetParent(transform,false);go.AddComponent<CitySkillVisual>().Initialize(cue,material);if(cue.Ultimate){bannerTime=1.15f;banner.SetActive(true);var look=SkillSequence.Looks[cue.Index];accent.color=title.color=look.Color;title.text="필살기\n"+cue.Skill.Name;var roster=CampaignRuntime.Instance?.Roster;portrait.sprite=roster!=null?roster.sprites[cue.Index]:null;} }
 public void Impact(SkillCastCue cue){if(cue.Cancelled)return;PlaySound(cue.Index,cue.Ultimate);if(cue.Ultimate&&Time.timeScale>0&&Camera.main!=null)Camera.main.GetComponent<CameraShaker>()?.Shake(.16f,.035f);}
 void Update(){if(bannerTime>0){bannerTime=Mathf.Max(0,bannerTime-Time.deltaTime);if(bannerTime<=0)banner.SetActive(false);}sound.volume=RuntimeAudioDirector.Muted?0:RuntimeAudioDirector.SfxVolume*.30f;}
 void PlaySound(int index,bool ultimate){int key=index+(ultimate?16:0);if(!clips.TryGetValue(key,out var clip)){int rate=22050;float seconds=ultimate?.48f:.20f;var samples=new float[Mathf.RoundToInt(rate*seconds)];float phase=0;for(int i=0;i<samples.Length;i++){float t=i/(float)rate,u=t/seconds;float hz=Mathf.Lerp(ultimate?180:420,ultimate?48:150,u)+(index%4)*24;phase+=hz*2*Mathf.PI/rate;float envelope=(1-Mathf.Exp(-t*90))*Mathf.Pow(1-u,2);float metallic=Mathf.Sin(phase*(2.2f+index*.025f))*.18f;float transient=Mathf.Sin(i*1.71f)*Mathf.Exp(-t*45)*.2f;samples[i]=(Mathf.Sin(phase)*.45f+metallic+transient)*envelope;}clip=AudioClip.Create("CitySkillSound_"+key,samples.Length,1,rate,false);clip.SetData(samples,0);clips.Add(key,clip);}sound.volume=RuntimeAudioDirector.Muted?0:RuntimeAudioDirector.SfxVolume*.30f;sound.PlayOneShot(clip);}
 void OnDestroy(){if(Instance==this)Instance=null;if(material!=null)Destroy(material);foreach(var clip in clips.Values)if(clip!=null)Destroy(clip);}
}

public sealed class CitySkillVisual : MonoBehaviour {
 const int Paths=14,Points=40;
 SkillCastCue cue;LineRenderer[] glow=new LineRenderer[Paths],core=new LineRenderer[Paths];Vector3[] points=new Vector3[Points];float age;
 public SkillCastCue Cue=>cue;
 public void Initialize(SkillCastCue value,Material material){cue=value;for(int i=0;i<Paths;i++){glow[i]=Line("Glow_"+i,material,18);core[i]=Line("Core_"+i,material,19);}Render();}
 LineRenderer Line(string name,Material material,int order){var go=new GameObject(name);go.transform.SetParent(transform,false);var line=go.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=true;line.positionCount=Points;line.numCapVertices=3;line.numCornerVertices=2;line.sortingOrder=order;line.textureMode=LineTextureMode.Stretch;return line;}
 void LateUpdate(){if(cue==null||cue.Cancelled||cue.Owner==null||!cue.Owner.IsAlive){Destroy(gameObject);return;}age=Mathf.Max(cue.Age,age+Time.deltaTime);if(age>=cue.Duration){Destroy(gameObject);return;}Render();}
 public void Render(){if(cue==null||cue.Owner==null)return;age=Mathf.Max(age,cue.Age);float w=cue.Windup;bool hit=cue.Impacted;float phase=hit?Mathf.Clamp01((age-w)/(cue.Duration-w)):Mathf.Clamp01(age/w);
  var source=cue.Owner.GetComponent<SpriteRenderer>();Vector3 origin=source!=null?source.bounds.center:cue.Owner.transform.position+Vector3.up*.7f;
  Vector3 target=hit&&cue.Targets.Count>0?cue.Targets[0]:origin;var look=SkillSequence.Looks[cue.Index];float radius=(cue.Ultimate?1.5f:.7f)*(hit?Mathf.Lerp(.45f,1.4f,phase):Mathf.Lerp(1,.35f,phase));float alpha=hit?Mathf.Pow(1-phase,.65f):.45f+.4f*phase;
  for(int path=0;path<Paths;path++){
   bool enabled=path<6||(path==6&&hit&&Vector3.Distance(origin,target)>.5f)||(path>=7&&path<12&&hit&&path-6<cue.Targets.Count&&path-6<6)||(path>=12&&hit&&cue.Ultimate);
   glow[path].enabled=core[path].enabled=enabled;if(!enabled)continue;
   for(int n=0;n<Points;n++){float t=n/(float)(Points-1);if(path==6){points[n]=Vector3.Lerp(origin,target,t);points[n].y+=Mathf.Sin(t*Mathf.PI)*.15f*(cue.Index%3-1);}
    else if(path>=12){float a=t*Mathf.PI*2;float flare=path==12?1.2f:1.45f+.10f*Mathf.Cos(a*10+phase*4);points[n]=target+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius*flare;}
    else if(path>=7){float a=t*Mathf.PI*2;points[n]=cue.Targets[path-6]+new Vector3(Mathf.Cos(a)*radius*.6f,Mathf.Sin(a)*radius*.35f,0);}
    else points[n]=target+Shape(cue.Index,path,t,radius,hit?phase:1-phase);
    points[n].z=-.3f;
   }
   glow[path].SetPositions(points);core[path].SetPositions(points);
   var c=look.Color;c.a=alpha*.22f;glow[path].startColor=glow[path].endColor=c;glow[path].startWidth=glow[path].endWidth=cue.Ultimate?.20f:.10f;
   c=Color.Lerp(look.Color,Color.white,cue.Ultimate?.60f:.25f);c.a=alpha*.95f;core[path].startColor=core[path].endColor=c;core[path].startWidth=core[path].endWidth=cue.Ultimate?.045f:.025f;
  }
 }
 // Distinct silhouettes: each motif has six moving strokes, beyond a palette swap.
 public static Vector3 Shape(int city,int line,float t,float r,float phase){
  float a=t*2*Mathf.PI,turn=line*Mathf.PI/3,spin=phase*Mathf.PI*.5f;Vector2 p;
  switch(city){
   case 0:p=line<2?new Vector2((t-.5f)*2,line==0?0:.12f):line<4?new Vector2((line-2)*.3f-.15f,(t-.5f)*1.6f):new Vector2(Mathf.Cos(a)*.7f,Mathf.Sin(a)*.7f);break;
   case 1:p=new Vector2((t-.5f)*2,Mathf.Sin(t*Mathf.PI*2+phase*4+line*.5f)*.2f+(line-2.5f)*.12f);break;
   case 2:a=t*Mathf.PI*1.3f+turn+spin;p=new Vector2(Mathf.Cos(a)*(1-t*.45f),Mathf.Sin(a)*(1-t*.45f));break;
   case 3:p=line<3?new Vector2((t-.5f)*2,(line-1)*.25f):new Vector2(Mathf.Cos(turn)*(t-.2f),Mathf.Sin(turn)*(t-.2f));break;
   case 4:p=new Vector2(Mathf.Cos(a),Mathf.Sin(a)*.32f);p=Rotate(p,turn+spin);break;
   case 5:p=new Vector2(Mathf.Cos(turn)*(t*.9f+.15f),Mathf.Sin(turn)*(t*.9f+.15f));break;
   case 6:float corner=turn;var h0=new Vector2(Mathf.Cos(corner),Mathf.Sin(corner));var h1=new Vector2(Mathf.Cos(corner+Mathf.PI/3),Mathf.Sin(corner+Mathf.PI/3));p=Vector2.Lerp(h0,h1,t)*(.8f+phase*.15f);break;
   case 7:a=t*Mathf.PI*2+turn+spin;p=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(.2f+t*.8f);break;
   case 8:p=Rotate(new Vector2((t-.5f)*2,(line%2==0?.1f:-.1f)*Mathf.Sin(t*Mathf.PI)),(line%2==0?1:-1)*Mathf.PI/4+line*.08f);break;
   case 9:p=new Vector2(Mathf.Sin(a)*(.2f+line*.1f),Mathf.Cos(a));break;
   case 10:p=line<3?new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(.65f+line*.13f):new Vector2(Mathf.Cos(turn+spin),Mathf.Sin(turn+spin))*t*.9f;break;
   case 11:float x=(line-2.5f)*.28f;float height=.5f+(line%3)*.25f;p=t<.5f?new Vector2(x,-.4f+t*2*height):new Vector2(x+(t-.5f)*.18f,-.4f+height);break;
   case 12:a=t*Mathf.PI*2;float petal=Mathf.Sin(t*Mathf.PI);p=Rotate(new Vector2(Mathf.Sin(a)*.22f,petal),turn+spin*.25f);break;
   case 13:float side=(line%3)*2*Mathf.PI/3;var v0=new Vector2(Mathf.Cos(side),Mathf.Sin(side));var v1=new Vector2(Mathf.Cos(side+2*Mathf.PI/3),Mathf.Sin(side+2*Mathf.PI/3));p=Vector2.Lerp(v0,v1,t)*(line<3?1:.62f);break;
   case 14:p=new Vector2((t-.5f)*2,Mathf.Sin(t*Mathf.PI*3+phase*5+line*.8f)*.3f+(line-2.5f)*.09f);break;
   default:p=new Vector2((t-.5f)*2,Mathf.Sin(t*Mathf.PI)*(.5f+line*.1f)*(line%2==0?1:-1));break;
  }
  return new Vector3(p.x*r,p.y*r,0);
 }
 static Vector2 Rotate(Vector2 p,float a)=>new Vector2(p.x*Mathf.Cos(a)-p.y*Mathf.Sin(a),p.x*Mathf.Sin(a)+p.y*Mathf.Cos(a));
}
