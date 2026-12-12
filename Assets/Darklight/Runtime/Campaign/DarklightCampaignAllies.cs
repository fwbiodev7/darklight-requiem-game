using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        GameObject ladyAlly, neroAlly;
        CircleCollider2D ladyAllyCollider, neroAllyCollider;
        Transform waitingLady;
        bool ladyFollowing;

        bool CanCallLady => Active&&!Training&&!ExploringNewRegion&&Progress.LadyAvailable&&
            Map!=null&&levelRoot!=null;

        void CallLady()
        {
            if(!CanCallLady)return;
            ladyFollowing=!ladyFollowing;
            if(ladyFollowing)StartCampaignAlly(true);
            else StopLadyAlly();
        }

        void StartCampaignAlly(bool lady)
        {
            if(Training||ExploringNewRegion||(lady?ladyAlly:neroAlly)!=null)return;

            Vector2 position = Map.SafeSpawn((Vector2)lab.Player.transform.position + new Vector2(-1.6f, .4f), .3f);
            var campaignAlly = new GameObject(lady ? "LadyApoio" : "NeroApoio");
            campaignAlly.transform.SetParent(levelRoot, false);
            campaignAlly.transform.position = position;

            var actor = AddProp(lady ? "LyraMoreau" : "KaelAliado", lady ? LadyMasterSprite() : bossFrames[0], position, 1.8f);
            actor.transform.SetParent(campaignAlly.transform, true);
            actor.transform.localPosition = Vector3.zero;
            if (lady)
            {
                waitingLady = levelRoot.Find("LyraMoreau");
                if (waitingLady != null) waitingLady.gameObject.SetActive(false);
            }

            var body = campaignAlly.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            if(lady)body.interpolation=RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var campaignAllyCollider = campaignAlly.AddComponent<CircleCollider2D>();
            campaignAllyCollider.radius = .28f;
            campaignAllyCollider.offset = Vector2.up * .18f;
            if(lady){ladyAlly=campaignAlly;ladyAllyCollider=campaignAllyCollider;}
            else{neroAlly=campaignAlly;neroAllyCollider=campaignAllyCollider;}
            if(ladyAllyCollider!=null&&neroAllyCollider!=null)
                Physics2D.IgnoreCollision(ladyAllyCollider,neroAllyCollider);
            campaignAlly.AddComponent<DarklightCombatant>();
            foreach (var collider in lab.Player.GetComponentsInChildren<Collider2D>())
                IgnoreCompanionContact(collider);
            foreach (var enemy in enemies)
                if (enemy != null) IgnoreCompanionContact(enemy.GetComponent<Collider2D>());

            campaignAlly.AddComponent<DarklightCampaignAlly>().Initialize(this, lab, lady,
                lady ? LadySkin : DarklightLadySkins.Requiem);
        }

        /// <summary>Master silhouette for the equipped body, falling back to the approved Lady art.</summary>
        Sprite LadyMasterSprite()
        {
            if (LadySkin != DarklightLadySkins.Requiem)
            {
                var skinArt = Resources.Load<Sprite>(DarklightLadySkins.MasterPath(LadySkin));
                if (skinArt != null) return skinArt;
            }
            return extras[1];
        }

        void IgnoreCompanionContact(Collider2D collider)
        {
            if(collider==null)return;
            if(ladyAllyCollider!=null)Physics2D.IgnoreCollision(ladyAllyCollider,collider);
            if(neroAllyCollider!=null)Physics2D.IgnoreCollision(neroAllyCollider,collider);
        }

        /// <summary>
        /// Actor bodies never block the player's feet. Navigation already ignores combatant colliders
        /// when it moves actors, so a solid enemy only ever produced one effect in practice: a pack
        /// could wedge the player against scenery and stop him from moving at all. Hits keep working
        /// because damage is resolved by overlap queries on the enemy collider, not by contact.
        /// </summary>
        void IgnorePlayerContact(Collider2D collider)
        {
            if(collider==null||lab?.Player==null)return;
            foreach(var playerCollider in lab.Player.GetComponentsInChildren<Collider2D>())
                if(playerCollider!=null)Physics2D.IgnoreCollision(collider,playerCollider);
        }

        void StopCampaignAlly()
        {
            StopNeroAlly();
            StopLadyAlly();
        }

        void StopNeroAlly() => RemoveCompanion(ref neroAlly,ref neroAllyCollider);

        void StopLadyAlly()
        {
            RemoveCompanion(ref ladyAlly,ref ladyAllyCollider);
            if(waitingLady!=null)waitingLady.gameObject.SetActive(Progress.LadyAvailable);
            waitingLady=null;
        }

        static void RemoveCompanion(ref GameObject companion,ref CircleCollider2D collider)
        {
            if(companion!=null)
            {
                companion.SetActive(false);
                Destroy(companion);
            }
            companion=null;
            collider=null;
        }

        void RegroupLady()
        {
            if(!ladyFollowing||!Progress.LadyAvailable)return;
            if(ladyAlly==null)StartCampaignAlly(true);
            else ladyAlly.GetComponent<DarklightCampaignAlly>().Regroup();
        }

        void FinishAllianceDialogue()
        {
            if (!Progress.TruceEnded) { GuideToFinalPortal(); return; }
            Speak(new[]{
                "NERO|A trégua acabou, Fabius. Ainda temos contas a acertar.",
                "FABIUS|Eu estarei aqui quando você voltar."
            }, GuideToFinalPortal);
        }
    }
}
