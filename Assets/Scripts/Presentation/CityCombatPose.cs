using UnityEngine;
// Authored weapon phases track real melee contact; cover only moves the visual, preserving selection/physics.
[DefaultExecutionOrder(900)]
public sealed class CityCombatPose : MonoBehaviour {
 SquadMemberController member;SpriteRenderer body,visual;CampaignRoster roster;int index;float cover,gait;Vector3 previousPosition;bool previousOff;
 public SpriteRenderer Visual => visual;
 void Start(){previousPosition=transform.position;member=GetComponent<SquadMemberController>();body=GetComponent<SpriteRenderer>();roster=CampaignRuntime.Instance?.Roster;index=CampaignRoster.IndexOf(member.Id);
  if(member.IsMelee){previousOff=body.forceRenderingOff;body.forceRenderingOff=true;visual=new GameObject("MeleePoseVisual").AddComponent<SpriteRenderer>();visual.transform.SetParent(transform,false);visual.sharedMaterial=body.sharedMaterial;}Update();}
 void Update(){if(member==null||roster==null||body==null||index<0||!member.IsMelee)return;
  gait+=(transform.position-previousPosition).magnitude/BattlefieldPerspective.ScaleAt(transform.position)*12f;previousPosition=transform.position;
  bool held=BattleTactics.Instance!=null&&BattleTactics.Instance.CoverHeld;cover=Mathf.MoveTowards(cover,held?1:0,Time.deltaTime*8);
  Sprite[] poses=held?roster.meleeRecovery:member.Melee.State==MeleeAttackState.Active?roster.meleeActive:member.Melee.State==MeleeAttackState.Recovery||member.Melee.State==MeleeAttackState.Returning?roster.meleeRecovery:roster.meleeReady;
  var cast=CombatAbilities.Instance?.CastFor(member.SlotIndex);var skillPose=cast!=null?SkillSequence.Pose(cast.Index,cast.Ultimate,cast.Age):new SkillBodyPose{Scale=Vector2.one};
  Sprite[] skillPoses=cast!=null?(cast.Age<cast.Windup?roster.meleeReady:cast.Age<cast.Windup+.15f?roster.meleeActive:roster.meleeRecovery):null;
  if(poses!=null&&index<poses.Length&&poses[index]!=null)body.sprite=poses[index];
  if(visual!=null){visual.sprite=skillPoses!=null&&index<skillPoses.Length&&skillPoses[index]!=null?skillPoses[index]:body.sprite;visual.color=body.color;visual.sortingOrder=body.sortingOrder;visual.sortingLayerID=body.sortingLayerID;visual.flipX=body.flipX;visual.enabled=body.enabled&&!previousOff;
   bool moving=cast==null&&(member.Melee.State==MeleeAttackState.Approaching||member.Melee.State==MeleeAttackState.Returning);float stride=moving?Mathf.Sin(gait):0;
   visual.transform.localRotation=Quaternion.Euler(0,0,stride*2+skillPose.Angle);
   visual.transform.localScale=new Vector3(skillPose.Scale.x,(1-.12f*cover)*skillPose.Scale.y,1);visual.transform.localPosition=new Vector3(0,-body.sprite.bounds.extents.y*.12f*cover+Mathf.Abs(stride)*.06f,0)+(Vector3)skillPose.Offset*body.sprite.bounds.size.y;}
 }
 void OnDestroy(){if(body!=null&&visual!=null)body.forceRenderingOff=previousOff;}
}
