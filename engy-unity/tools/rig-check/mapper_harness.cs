// Offline test harness. This is not the Unity Engine.
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace UnityEngine {
 public enum HumanBodyBones {
  Hips = 0, LeftUpperLeg = 1, RightUpperLeg = 2, LeftLowerLeg = 3, RightLowerLeg = 4, LeftFoot = 5, RightFoot = 6, Spine = 7, Chest = 8, UpperChest = 54, Neck = 9, Head = 10, LeftShoulder = 11, RightShoulder = 12, LeftUpperArm = 13, RightUpperArm = 14, LeftLowerArm = 15, RightLowerArm = 16, LeftHand = 17, RightHand = 18, LeftToes = 19, RightToes = 20, LeftEye = 21, RightEye = 22, Jaw = 23, LeftThumbProximal = 24, LeftThumbIntermediate = 25, LeftThumbDistal = 26, LeftIndexProximal = 27, LeftIndexIntermediate = 28, LeftIndexDistal = 29, LeftMiddleProximal = 30, LeftMiddleIntermediate = 31, LeftMiddleDistal = 32, LeftRingProximal = 33, LeftRingIntermediate = 34, LeftRingDistal = 35, LeftLittleProximal = 36, LeftLittleIntermediate = 37, LeftLittleDistal = 38, RightThumbProximal = 39, RightThumbIntermediate = 40, RightThumbDistal = 41, RightIndexProximal = 42, RightIndexIntermediate = 43, RightIndexDistal = 44, RightMiddleProximal = 45, RightMiddleIntermediate = 46, RightMiddleDistal = 47, RightRingProximal = 48, RightRingIntermediate = 49, RightRingDistal = 50, RightLittleProximal = 51, RightLittleIntermediate = 52, RightLittleDistal = 53, LastBone = 55
 }
 public struct Vector3 {
  public float x,y,z;
  public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
  public float this[int i]{get{return i==0?x:i==1?y:z;}set{if(i==0)x=value;else if(i==1)y=value;else z=value;}}
  public static Vector3 zero{get{return new Vector3(0,0,0);}}
  public static Vector3 right{get{return new Vector3(1,0,0);}}
  public static Vector3 up{get{return new Vector3(0,1,0);}}
  public static Vector3 forward{get{return new Vector3(0,0,1);}}
  public static Vector3 operator+(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}
  public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}
  public static Vector3 operator-(Vector3 a){return new Vector3(-a.x,-a.y,-a.z);}
  public static Vector3 operator*(Vector3 a,float b){return new Vector3(a.x*b,a.y*b,a.z*b);}
  public static bool operator==(Vector3 a,Vector3 b){return Dot(a-b,a-b)<9.99999944E-11f;}
  public static bool operator!=(Vector3 a,Vector3 b){return !(a==b);}
  public override bool Equals(object o){return o is Vector3 && this==(Vector3)o;}
  public override int GetHashCode(){return x.GetHashCode()^y.GetHashCode()^z.GetHashCode();}
  public static float Dot(Vector3 a,Vector3 b){return a.x*b.x+a.y*b.y+a.z*b.z;}
  public static Vector3 Cross(Vector3 a,Vector3 b){return new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);}
  public float magnitude{get{return (float)Math.Sqrt(Dot(this,this));}}
  public Vector3 normalized{get{float m=magnitude;return m>1e-5f?this*(1f/m):zero;}}
  public static Vector3 Normalize(Vector3 a){return a.normalized;}
  public static float Distance(Vector3 a,Vector3 b){return (a-b).magnitude;}
  public static float Angle(Vector3 a,Vector3 b){
   double d=Math.Sqrt((double)Dot(a,a)*Dot(b,b));
   if(d<1e-15)return 0;
   return (float)(Math.Acos(Math.Max(-1,Math.Min(1,Dot(a,b)/d)))*180/Math.PI);
  }
  public override string ToString(){return "("+x+", "+y+", "+z+")";}
 }
 public struct Quaternion {
  public float x,y,z,w;
  public Quaternion(float x,float y,float z,float w){this.x=x;this.y=y;this.z=z;this.w=w;}
  public static Quaternion identity{get{return new Quaternion(0,0,0,1);}}
  public static Quaternion Inverse(Quaternion q){float n=q.x*q.x+q.y*q.y+q.z*q.z+q.w*q.w;return new Quaternion(-q.x/n,-q.y/n,-q.z/n,q.w/n);}
  public static Quaternion operator*(Quaternion a,Quaternion b){
   return new Quaternion(
    a.w*b.x+a.x*b.w+a.y*b.z-a.z*b.y,
    a.w*b.y+a.y*b.w+a.z*b.x-a.x*b.z,
    a.w*b.z+a.z*b.w+a.x*b.y-a.y*b.x,
    a.w*b.w-a.x*b.x-a.y*b.y-a.z*b.z);
  }
  public static Vector3 operator*(Quaternion q,Vector3 v){
   Vector3 u=new Vector3(q.x,q.y,q.z);
   Vector3 t=Vector3.Cross(u,v)*2;
   return v+t*q.w+Vector3.Cross(u,t);
  }
  public static Quaternion FromToRotation(Vector3 from,Vector3 to){
   Vector3 a=from.normalized,b=to.normalized;
   float d=Vector3.Dot(a,b);
   if(d<-.999999f){
    Vector3 axis=Vector3.Cross(Math.Abs(a.x)<.9f?Vector3.right:Vector3.up,a).normalized;
    return new Quaternion(axis.x,axis.y,axis.z,0);
   }
   Vector3 c=Vector3.Cross(a,b);
   float w=1+d;
   float n=(float)Math.Sqrt(c.x*c.x+c.y*c.y+c.z*c.z+w*w);
   return new Quaternion(c.x/n,c.y/n,c.z/n,w/n);
  }
  public static Quaternion LookRotation(Vector3 forward,Vector3 upward){
   Vector3 z=forward.normalized;
   Vector3 x=Vector3.Cross(upward,z).normalized;
   Vector3 y=Vector3.Cross(z,x);
   float m00=x.x,m01=y.x,m02=z.x;
   float m10=x.y,m11=y.y,m12=z.y;
   float m20=x.z,m21=y.z,m22=z.z;
   Quaternion q;
   float tr=m00+m11+m22;
   if(tr>0){float s=(float)Math.Sqrt(tr+1)*2;q=new Quaternion((m21-m12)/s,(m02-m20)/s,(m10-m01)/s,.25f*s);}
   else if(m00>m11&&m00>m22){float s=(float)Math.Sqrt(1+m00-m11-m22)*2;q=new Quaternion(.25f*s,(m01+m10)/s,(m02+m20)/s,(m21-m12)/s);}
   else if(m11>m22){float s=(float)Math.Sqrt(1+m11-m00-m22)*2;q=new Quaternion((m01+m10)/s,.25f*s,(m12+m21)/s,(m02-m20)/s);}
   else{float s=(float)Math.Sqrt(1+m22-m00-m11)*2;q=new Quaternion((m02+m20)/s,(m12+m21)/s,.25f*s,(m10-m01)/s);}
   return q;
  }
 }
 public static class Mathf {
  public static float Abs(float a){return Math.Abs(a);}
  public static float Clamp(float v,float a,float b){return Math.Max(a,Math.Min(b,v));}
  public static float Log(float v,float b){return (float)Math.Log(v,b);}
  public static float Sign(float v){return v>=0?1:-1;}
 }
 public static class Debug {
  public static void Log(object o){Console.Error.WriteLine(o);}
  public static void LogError(object o){Console.Error.WriteLine(o);}
 }
 public class Transform:IEnumerable {
  static int next=1;
  int id;
  public string name;
  public Vector3 position;
  public Transform parent;
  public List<Transform> children=new List<Transform>();
  public Transform(string n){name=n;id=next++;}
  public int childCount{get{return children.Count;}}
  public int GetInstanceID(){return id;}
  public IEnumerator GetEnumerator(){return children.GetEnumerator();}
 }
}
namespace UnityEditor {
 static class SimpleProfiler {public static void Begin(string s){} public static void End(){}}
 static class ObjectNames {
  public static string NicifyVariableName(string s){
   s=System.Text.RegularExpressions.Regex.Replace(s,"([a-z0-9])([A-Z])","$1 $2");
   return s.Replace("_"," ");
  }
 }
 static class AvatarSetupTool {
  public static Quaternion AvatarComputeOrientation(Vector3 leftLeg, Vector3 rightLeg, Vector3 leftArm, Vector3 rightArm) {
   Vector3 right=(Vector3.Normalize(rightLeg-leftLeg)+Vector3.Normalize(rightArm-leftArm)).normalized;
   Vector3 up=Vector3.Normalize((leftArm+rightArm)*0.5f-(leftLeg+rightLeg)*0.5f);
   if (Math.Abs(right.x*right.y)<0.05f && Math.Abs(right.y*right.z)<0.05f && Math.Abs(right.z*right.x)<0.05f) {
    int axis=0;
    for(int i=1;i<3;i++) if(Math.Abs(up[i])>Math.Abs(up[axis])) axis=i;
    float sign=Mathf.Sign(up[axis]);
    up=Vector3.zero; up[axis]=sign;
   }
   Vector3 forward=Vector3.Cross(right,up);
   if(forward==Vector3.zero || up==Vector3.zero) return Quaternion.identity;
   return Quaternion.LookRotation(forward,up);
  }
 }
}
public static class Program {
 public static void Main(string[] args){
  Transform root=new Transform("ImportedPrefab");
  List<Transform> nodes=new List<Transform>();
  Dictionary<Transform,bool> valid=new Dictionary<Transform,bool>();
  int activeBranches=0;
  foreach(string line in File.ReadAllLines(args[0])){
   string[] p=line.Split('\t');
   int parent=int.Parse(p[0]);
   Transform t=new Transform(System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(p[5])));
   t.position=new Vector3(float.Parse(p[1],CultureInfo.InvariantCulture),float.Parse(p[2],CultureInfo.InvariantCulture),float.Parse(p[3],CultureInfo.InvariantCulture));
   t.parent=parent<0?root:nodes[parent];
   t.parent.children.Add(t);
   nodes.Add(t);
   if(p[4]!="-")valid[t]=p[4]=="1";
   if(parent<0&&p[4]!="-")activeBranches++;
  }
  valid[root]=activeBranches>1;
  Dictionary<int,Transform> map=UnityEditor.AvatarAutoMapper.MapBones(root,valid);
  foreach(var kv in map)Console.WriteLine(((HumanBodyBones)kv.Key).ToString()+"\t"+kv.Value.name);
 }
}
