using System;using System.Collections;using UnityEngine;using UnityEngine.UI;
namespace RogueLike25D.GAS
{
    public static class HudGlyphVerification
    {
        public static IEnumerator Run(Action<bool,string> check)
        {
            var hud=UnityEngine.Object.FindAnyObjectByType<GASHud>();var field=typeof(GASHud).GetField("difficulty",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);var label=(Text)field.GetValue(hud);
            // Exercise the shared atlas with new glyph sizes, as IMGUI status/menus do in a long run.
            foreach(int size in new[]{23,31,47,61})label.font.RequestCharactersInTexture("蚀月蛛母区域封锁基础技能0123456789",size,FontStyle.Normal);
            var generator=new TextGenerator();var settings=label.GetGenerationSettings(label.rectTransform.rect.size);settings.scaleFactor*=InkText.SampleScale;generator.Populate(label.text,settings);
            yield return null;yield return null;yield return new WaitForEndOfFrame();
            generator.Invalidate();generator.Populate(label.text,settings);yield return null;yield return new WaitForEndOfFrame();
            var mesh=label.canvasRenderer.GetMesh();var uv=mesh?mesh.uv:Array.Empty<Vector2>();var expected=generator.verts;bool equal=uv.Length==expected.Count;
            for(int i=0;equal&&i<uv.Length;i++)equal=Vector2.Distance(uv[i],new Vector2(expected[i].uv0.x,expected[i].uv0.y))<.00001f;
            check(equal,"boss HUD glyph UVs match freshly generated text after shared font-atlas repacking");
        }
    }
}
