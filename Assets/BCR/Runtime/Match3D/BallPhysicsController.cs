using UnityEngine;
namespace BCR.IPL.Match3D{
[RequireComponent(typeof(Rigidbody),typeof(SphereCollider))]
public sealed class BallPhysicsController:MonoBehaviour{
Rigidbody body;float swing,spin;bool launched;
void Awake(){body=GetComponent<Rigidbody>();body.mass=.16f;body.drag=.015f;body.angularDrag=.02f;GetComponent<SphereCollider>().radius=.11f;}
public void ResetAt(Vector3 p){launched=false;body.isKinematic=true;body.velocity=Vector3.zero;body.angularVelocity=Vector3.zero;transform.position=p;var t=GetComponent<TrailRenderer>();if(t)t.Clear();}
public void Launch(Vector3 direction,float force,float lift,float swingAmount,float spinAmount){swing=swingAmount;spin=spinAmount;body.isKinematic=false;body.velocity=direction.normalized*force+Vector3.up*lift;launched=true;}
void FixedUpdate(){if(!launched||body.isKinematic)return;if(body.velocity.sqrMagnitude>.1f){Vector3 side=Vector3.Cross(body.velocity.normalized,Vector3.up);body.AddForce(side*swing,ForceMode.Acceleration);body.AddTorque(Vector3.up*spin,ForceMode.Acceleration);}}
void OnCollisionEnter(Collision c){if(c.gameObject.name=="Oval Ground")body.velocity=new Vector3(body.velocity.x,Mathf.Abs(body.velocity.y)*.42f,body.velocity.z);}
}}
