using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class RetainedAssetIdentityTests {
    [TestCase("city_london", 10, "fafcc41ed16ad6d4abd50702ab97c0f3")]
    [TestCase("city_newyork", 11, "64b6e77c53344d7468bce42c6b0e61a2")]
    public void OriginalCityFramesRemainBoundToTheirSerializedRosterIds(string city, int index, string guid) {
        string path = "Assets/Sprites/Character/CityCombat/" + city + ".png";
        Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(path));
        var frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(x => x.name).ToArray();
        Assert.That(frames.Length, Is.EqualTo(4));
        long[] ids = index == 10
            ? new[] { 8563732454698813747L, -8556295526880382871L, -1018660154407227222L, 8840182866311706158L }
            : new[] { -728592749720661254L, -5895691871193644147L, 2817307983124151041L, 3326821806118407259L };
        for (int i = 0; i < 4; i++) {
            Assert.That(frames[i].name, Is.EqualTo(city + "_" + i));
            Assert.That(frames[i].rect, Is.EqualTo(new Rect(i * 543, 0, 543, 724)));
            AssertIdentity(frames[i], guid, ids[i]);
        }
        var roster = Resources.Load<CampaignRoster>("Campaign/Roster");
        Assert.That(roster.sprites[index], Is.SameAs(frames[0]));
        Assert.That(roster.battleSprites[index], Is.SameAs(frames[1]));
        Assert.That(roster.meleeReady[index], Is.SameAs(frames[1]));
        Assert.That(roster.meleeActive[index], Is.SameAs(frames[2]));
        Assert.That(roster.meleeRecovery[index], Is.SameAs(frames[3]));
    }

    [Test]
    public void OriginalSupportPortraitCropsRemainBoundToTheirSerializedRosterIds() {
        const string guid = "34c157b2d8860984d8715b87cdd011a2";
        const string path = "Assets/Sprites/Character/support_squad.png";
        Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(path));
        var frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        Assert.That(frames.Length, Is.EqualTo(3));
        string[] names = { "foxtrot", "golf", "hotel" };
        long[] ids = { 1379840607545736569L, 7912326013069866617L, -3685762725900199594L };
        // Hand-checked alpha > 48 crops from the original 1717x916 sheet and existing 3-cell rule.
        Rect[] rects = { new Rect(106, 21, 402, 865), new Rect(620, 25, 524, 877), new Rect(1144, 20, 554, 881) };
        var roster = Resources.Load<CampaignRoster>("Campaign/Roster");
        for (int i = 0; i < 3; i++) {
            var frame = frames.Single(x => x.name == names[i]);
            Assert.That(frame.rect, Is.EqualTo(rects[i]));
            AssertIdentity(frame, guid, ids[i]);
            Assert.That(roster.sprites[i + 5], Is.SameAs(frame));
        }
    }

    private static void AssertIdentity(Sprite frame, string expectedGuid, long expectedId) {
        Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(frame, out string guid, out long id), Is.True);
        Assert.That(guid, Is.EqualTo(expectedGuid));
        Assert.That(id, Is.EqualTo(expectedId));
        Assert.That(frame.pixelsPerUnit, Is.EqualTo(100));
        Assert.That(frame.pivot.x / frame.rect.width, Is.EqualTo(.5f).Within(.001f));
        Assert.That(frame.pivot.y / frame.rect.height, Is.EqualTo(.5f).Within(.001f));
    }
}
