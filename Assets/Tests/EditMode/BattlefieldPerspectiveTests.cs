using NUnit.Framework;
using UnityEngine;

public class BattlefieldPerspectiveTests {
    [Test] public void GroundRowsShareScaleAndSpeedRegardlessOfHorizontalLane() {
        foreach(float y in new[]{.7f,2.1f,3.8f,5.5f,8f}) {
            var a=new Vector2(-3,y);var b=new Vector2(16,y);
            Assert.AreEqual(BattlefieldPerspective.OrderAt(a),BattlefieldPerspective.OrderAt(b));
            Assert.AreEqual(BattlefieldPerspective.ScaleAt(a),BattlefieldPerspective.ScaleAt(b));
            Assert.AreEqual(BattlefieldPerspective.SpeedAt(a),BattlefieldPerspective.SpeedAt(b));
        }
    }
    [Test] public void ApproachingActorsGrowAndAccelerateContinuously() {
        float scale=0,speed=0;
        for(int i=0;i<=100;i++) {
            var p=Vector2.Lerp(new Vector2(14,5.5f),new Vector2(5,2.1f),i/100f);
            float nextScale=BattlefieldPerspective.ScaleAt(p),nextSpeed=BattlefieldPerspective.SpeedAt(p);
            Assert.GreaterOrEqual(nextScale,scale);Assert.GreaterOrEqual(nextSpeed,speed);
            if(i>0)Assert.Less(nextScale-scale,.005f);
            scale=nextScale;speed=nextSpeed;
        }
        Assert.AreEqual(1,scale,.0001f);
        Assert.Greater(speed/BattlefieldPerspective.SpeedAt(new Vector2(14,5.5f)),3f);
    }
    [Test] public void FullDepthTransitNormalizationPreservesNominalTravelDuration() {
        double relativeTime=0;const int steps=10000;
        for(int i=0;i<steps;i++) {
            float y=Mathf.Lerp(5.5f,2.1f,(i+.5f)/steps);
            relativeTime+=1.0/BattlefieldPerspective.SpeedAt(new Vector2(0,y))/steps;
        }
        Assert.That(relativeTime,Is.EqualTo(1).Within(.0001));
    }
}
