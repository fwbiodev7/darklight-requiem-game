using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightTransformationLifecycleTests
    {
        [UnityTest]
        public IEnumerator AscensionReusesSixParticlesAndReleasesThemAtRest()
        {
            var actor = new GameObject("Presentation test");
            try
            {
                var body = actor.AddComponent<SpriteRenderer>();
                var layer = new GameObject("Accents");
                layer.transform.SetParent(actor.transform, false);
                var fx = layer.AddComponent<DarklightAscensionParticles>();
                foreach (var form in new[] { 1, 2, 3, 1 })
                {
                    bool stories = form == 3;
                    fx.PresentAccents(body, stories ? 2 : form, stories, true, .55f, 1.35f);
                    var pool = layer.GetComponentsInChildren<SpriteRenderer>();
                    Assert.That(pool.Length, Is.EqualTo(6));
                    foreach (var p in pool)
                    {
                        Assert.That(p.sprite, Is.Not.Null);
                        Assert.That(p.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                        Assert.That(p.sortingOrder, Is.LessThan(body.sortingOrder));
                    }
                    Assert.That(pool[3].sprite.texture.name, Is.EqualTo(stories ? "TimeBranches" : "Ascension"));
                    fx.PresentAccents(body, stories ? 2 : form, stories, false, 1, .55f);
                    Assert.That(layer.activeSelf, Is.False);
                }
                yield return null;
            }
            finally { Object.Destroy(actor); }
        }

        [UnityTest]
        public IEnumerator BranchesStayRootedAndDissolveBeforeControlReturns()
        {
            var actor = new GameObject("Timeline test");
            try
            {
                var body = actor.AddComponent<SpriteRenderer>();
                var layer = new GameObject("Weave");
                layer.transform.SetParent(actor.transform, false);
                var fx = layer.AddComponent<DarklightAscensionParticles>();
                float previous = 0;
                for (int tick = 1; tick < 120; tick++)
                {
                    float progress = tick / 120f;
                    fx.PresentAccents(body, 2, true, true, progress, 1.35f);
                    var branch = layer.transform.GetChild(2);
                    Assert.That(branch.localPosition.y, Is.InRange(0f, .05f));
                    if (tick > 1) Assert.That(branch.localScale.x - previous, Is.InRange(0f, .065f));
                    previous = branch.localScale.x;
                    if (progress < .85f) continue;
                    for (int j = 2; j < 6; j++)
                        Assert.That(layer.transform.GetChild(j).GetComponent<SpriteRenderer>().color.a, Is.Zero);
                }
                fx.PresentAccents(body, 2, true, true, 1, 1.35f);
                Assert.That(layer.activeSelf, Is.False);
                yield return null;
            }
            finally { Object.Destroy(actor); }
        }

        [UnityTest]
        public IEnumerator DisablingPresentationDuringLiftRestoresOnlyTheVisual()
        {
            var actor=new GameObject("PlayMode presentation lifecycle actor");
            try
            {
                actor.transform.position=new Vector3(3,4,0);
                var visual=new GameObject("Complete figure");visual.transform.SetParent(actor.transform,false);
                var renderer=visual.AddComponent<SpriteRenderer>();
                var transition=actor.AddComponent<DarklightTransformationPresentation>();
                transition.Present(renderer,.5f,true);
                yield return null;
                Assert.That(transition.VisualHeight,Is.GreaterThan(0));
                transition.enabled=false;yield return null;
                Assert.That(transition.VisualHeight,Is.Zero);
                Assert.That(visual.transform.position,Is.EqualTo(DarklightCharacterView.SnapRenderPosition(actor.transform.position)));
                Assert.That(actor.transform.position,Is.EqualTo(new Vector3(3,4,0)));
            }
            finally{Object.Destroy(actor);}
        }
        [UnityTest]
        public IEnumerator DisablingLuciusDuringEntryClearsLiftAuraAndDamageGate()
        {
            var actor=new GameObject("PlayMode Arconte lifecycle actor");
            try
            {
                var origin = new Vector3(3.137f, -2.311f, 0f);
                actor.transform.position = origin;
                var body = actor.AddComponent<Rigidbody2D>();
                body.gravityScale = 0;
                body.constraints = RigidbodyConstraints2D.FreezeAll;
                actor.AddComponent<CircleCollider2D>();
                var health=actor.AddComponent<HealthSystem>();health.SetMaxHealth(260,false);
                var view=actor.AddComponent<DarklightLuciusView>();
                var enemy=actor.AddComponent<DarklightEnemy>();enemy.InitializeLucius(new CombatLoadout(),view);
                health.TakeDamage(health.MaxHealth*.5f);
                enemy.TickLucius(null,null,DarklightEnemy.LuciusTransformationDuration*.6f);
                var transition=actor.GetComponent<DarklightTransformationPresentation>();
                Assert.That(DarklightOfficialTransitionBank.IsAuthored(view.Renderer.sprite),Is.True);
                if(transition!=null)Assert.That(transition.VisualHeight,Is.Zero);
                Assert.That(enemy.LuciusTransforming,Is.True);Assert.That(enemy.AcceptDamage,Is.False);
                enemy.enabled=false;
                Assert.That(view.Renderer.transform.position,Is.EqualTo(DarklightCharacterView.SnapRenderPosition(origin)),
                    "Cancellation restores the grounded visual before the next LateUpdate.");
                yield return null;
                Assert.That(actor.transform.position,Is.EqualTo(origin));
                Assert.That(enemy.LuciusTransforming,Is.False);Assert.That(enemy.AcceptDamage,Is.True);
                if(transition!=null)Assert.That(transition.VisualHeight,Is.Zero);
                Assert.That(DarklightOfficialTransitionBank.IsAuthored(view.Renderer.sprite),Is.False);
                Assert.That(view.Renderer.transform.position,Is.EqualTo(DarklightCharacterView.SnapRenderPosition(actor.transform.position)));
                foreach(var effect in actor.GetComponentsInChildren<MeshRenderer>())
                    Assert.That(effect.enabled,Is.False,effect.name);
            }
            finally{Object.Destroy(actor);}
        }
    }
}
