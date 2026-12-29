using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Darklight.Tests
{
    public sealed class DarklightVideo0662PlayTests
    {
        [UnityTest]
        public IEnumerator ZoomChangesFramingAndWideMapClampingRemainsFinite()
        {
            float priorZoom=DarklightSettings0662.Current.zoom;
            float priorShake=DarklightSettings0662.Current.shake;
            var target=new GameObject("Video0662Target");
            var cameraObject=new GameObject("Video0662Camera");
            try
            {
                var camera=cameraObject.AddComponent<Camera>();camera.aspect=21f/9;
                var follow=cameraObject.AddComponent<DarklightLabCamera>();
                follow.target=target.transform; follow.bounds=new Rect(-50,-50,100,100);
                DarklightSettings0662.Current.shake=0;
                DarklightSettings0662.Current.zoom=.8f;
                yield return null;
                float wider=camera.orthographicSize;
                DarklightSettings0662.Current.zoom=1.4f;
                yield return null;
                Assert.That(camera.orthographicSize,Is.LessThan(wider));
                follow.bounds=new Rect(-1,-1,2,2);
                target.transform.position=new Vector3(50,50,0);
                yield return null;
                Assert.That(float.IsNaN(camera.transform.position.x),Is.False);
                Assert.That(float.IsNaN(camera.transform.position.y),Is.False);
                Assert.That(camera.transform.position.x,Is.InRange(-1f,1f));
                Assert.That(camera.transform.position.y,Is.InRange(-1f,1f));
            }
            finally
            {
                DarklightSettings0662.Current.zoom=priorZoom;
                DarklightSettings0662.Current.shake=priorShake;
                Object.Destroy(cameraObject);Object.Destroy(target);
            }
        }
    }
}
