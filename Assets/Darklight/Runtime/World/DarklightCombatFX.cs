using UnityEngine;
namespace Darklight
{
    public sealed class DarklightCombatFX : MonoBehaviour
    {
        static readonly System.Collections.Generic.List<DarklightCombatFX> pool=new();
        static readonly MaterialPropertyBlock echoBlock=new();
        static Sprite ladyBullet, ladyArrow, sylvieArrow, veilBolt, spectralShard, arrowStreak;
        static readonly int MainTexture=Shader.PropertyToID("_MainTex");
        SpriteRenderer art;Vector2 drift;float age,life;Color tint;MaterialPropertyBlock block;
        Vector3 flightStart,flightEnd;
        DarklightMapDefinition flightMap;
        bool bulletFlight,bulletImpact;
        internal enum ImpactStyle { Normal, Ruptura, Serafim, Arconte }

        internal static ImpactStyle StyleForForm(int form) => form switch
        {
            1 => ImpactStyle.Ruptura,
            DarklightPlayableScope.FinalForm => ImpactStyle.Serafim,
            _ => ImpactStyle.Normal
        };

        public static void Impact(Vector3 position,bool heavy,Color? contactTint=null) =>
            Impact(position,heavy,contactTint,ImpactStyle.Normal);

        internal static void Impact(Vector3 position,bool heavy,Color? contactTint,ImpactStyle style,bool projected=false,bool emitVisual=true)
        {
            var game=DarklightCampaign.Instance;if(game==null)return;
            if(emitVisual)
            {
                bool stories=game.EquippedCosmetic==1;
                int form=game.PresentedForm;
                bool fists=(int)(game.Weapons?.Equipped?.id??0)==DarklightRuinFistsProfile.WeaponIndex;
                Vector2 dir=DarklightCombatLab.Instance?.Player?.Model?.Facing??Vector2.right;
                if(!DarklightPixelFXBank.PlayStrike(position+Vector3.up*(projected?0:.65f),dir,heavy,fists,stories,form,false))
                {
                    DarklightPixelContactBurst.TryEmit(position,heavy,projected);
                    DarklightCombatImpacts.Emit(position,heavy,style,projected);
                }
            }
            if(style==ImpactStyle.Normal)
            {
                if(contactTint.HasValue)
                    DarklightRemaster.ContactLight(position+Vector3.up*(projected?0:.55f),contactTint.Value,
                        heavy?.93f:.62f,heavy?2.9f:2.1f,heavy?.20f:.13f);
            }
            else
            {
                var color=DarklightCombatImpacts.StyleColor(style);
                float strength=heavy?(style==ImpactStyle.Serafim?1.12f:.92f):.46f;
                DarklightRemaster.ContactLight(position+Vector3.up*(projected?0:.28f),color,strength,
                    heavy?(style==ImpactStyle.Serafim?3.15f:2.45f):1.55f,heavy?.18f:.10f);
                if(heavy&&style==ImpactStyle.Arconte)
                    DarklightRemaster.ContactLight(position+Vector3.up*(projected?0:.75f),DarklightRemaster.ArconteViolet,.40f,1.65f,.13f);
            }
            DarklightCombatLab.Instance.WorldCamera.GetComponent<DarklightLabCamera>().Impulse(heavy?2:1);
        }
        public static void LadyShot(Vector2 muzzle, Vector2 target, bool hit)
        {
            var game = DarklightCampaign.Instance;
            if(game==null)return;
            var travel = target - muzzle;
            if (travel.sqrMagnitude < .01f) return;
            bool reduced = game.ReducedFlashes;
            DarklightRemaster.ContactLight(muzzle,new Color(1f,.61f,.24f),.82f,1.75f,.09f);
            if(hit)DarklightRemaster.ContactLight(target,new Color(1f,.76f,.39f),.62f,1.65f,.13f);
            if(!reduced&&game.extras?.Length>5&&game.extras[5]!=null)
                Create(game.extras[5],game.pixelMaterial,muzzle,.20f,.065f,new Color(1f,.65f,.32f)).art.sortingOrder=31000;
            var bullet=Create(LadyArrowSprite(),game.pixelMaterial,muzzle,.16f,
                Mathf.Clamp(travel.magnitude/23f,.14f,.26f),new Color(1f,1f,1f,reduced?.74f:1f));
            bullet.art.sortingOrder=31000;
            bullet.transform.rotation=Quaternion.Euler(0f,0f,Mathf.Atan2(travel.y,travel.x)*Mathf.Rad2Deg);
            bullet.block.SetTexture(MainTexture,bullet.art.sprite.texture);
            bullet.art.SetPropertyBlock(bullet.block);
            bullet.flightStart=muzzle;bullet.flightEnd=target;bullet.flightMap=game.Map;
            bullet.bulletFlight=true;bullet.bulletImpact=hit&&!reduced;
            DarklightProjectilePresentation.Configure(bullet.art,travel,true,DarklightProjectileStyle.Arrow);
        }
        internal static void ProjectileContact(Vector2 position,Color tint)
        {
            var game=DarklightCampaign.Instance;
            if(game==null||game.ReducedFlashes||game.extras?.Length<=5||game.extras[5]==null)return;
            var spark=Create(game.extras[5],game.pixelMaterial,position,.16f,.11f,tint);
            spark.art.sortingOrder=DarklightSorting.OrderForY(position.y)+1;
            DarklightRemaster.ContactLight(position,tint,.33f,1.05f,.085f);
        }

        static Sprite LoadProjectileArt(string resourceName, Vector2 pivot)
        {
            var tex = Resources.Load<Texture2D>("Darklight/Projectiles/" + resourceName);
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, 100, 0, SpriteMeshType.FullRect);
        }

        public static Sprite LadyBulletSprite()
        {
            if (ladyBullet != null) return ladyBullet;
            ladyBullet = LoadProjectileArt("ShooterBullet", new Vector2(.82f, .5f));
            if (ladyBullet != null) return ladyBullet;
            var texture=new Texture2D(9,3,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[27];
            var hot=new Color32(255,219,126,255);
            for(int x=0;x<9;x++)pixels[9+x]=x<3?new Color32(215,58,34,225):hot;
            for(int x=4;x<8;x++){pixels[x]=new Color32(255,148,54,230);pixels[18+x]=new Color32(255,148,54,230);}
            pixels[16]=new Color32(255,255,241,255);
            texture.SetPixels32(pixels);texture.Apply(false,true);
            ladyBullet=Sprite.Create(texture,new Rect(0,0,9,3),new Vector2(.76f,.5f),100,0,SpriteMeshType.FullRect);
            return ladyBullet;
        }

        static Sprite BuildArrowSprite(bool sylvie)
        {
            const int w = 15, h = 5;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            void Set(int x, int y, Color32 c) { if (x >= 0 && x < w && y >= 0 && y < h) pixels[y * w + x] = c; }

            var tipCore = sylvie ? new Color32(236, 255, 245, 255) : new Color32(246, 250, 255, 255);
            var tipEdge = sylvie ? new Color32(102, 242, 164, 255) : new Color32(182, 202, 224, 255);
            var tipDark = sylvie ? new Color32(26, 118, 68, 255) : new Color32(92, 110, 134, 255);
            var shaft   = sylvie ? new Color32(184, 236, 204, 255) : new Color32(204, 148, 82, 255);
            var nock    = sylvie ? new Color32(72, 190, 126, 255) : new Color32(130, 82, 40, 255);
            var fletchA = sylvie ? new Color32(78, 232, 142, 255) : new Color32(226, 88, 76, 255);
            var fletchB = sylvie ? new Color32(232, 255, 240, 255) : new Color32(246, 236, 214, 255);

            // Feathers (fletching) at x=0..3
            Set(0, 1, fletchA); Set(1, 1, fletchB); Set(2, 1, fletchA);
            Set(0, 3, fletchA); Set(1, 3, fletchB); Set(2, 3, fletchA);
            Set(0, 2, nock); Set(1, 2, nock);
            // Thin shaft at y=2, x=2..10
            for (int x = 2; x <= 10; x++) Set(x, 2, shaft);
            // Arrowhead at x=10..14
            Set(10, 1, tipDark); Set(10, 3, tipDark);
            Set(11, 0, tipDark); Set(11, 1, tipEdge); Set(11, 2, tipCore); Set(11, 3, tipEdge); Set(11, 4, tipDark);
            Set(12, 1, tipEdge); Set(12, 2, tipCore); Set(12, 3, tipEdge);
            Set(13, 1, tipDark); Set(13, 2, tipCore); Set(13, 3, tipDark);
            Set(14, 2, tipCore);

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.80f, .5f), 100, 0, SpriteMeshType.FullRect);
        }

        public static Sprite LadyArrowSprite() => ladyArrow ??= LoadProjectileArt("LadyArrow", new Vector2(.84f, .5f)) ?? BuildArrowSprite(false);
        public static Sprite SylvieArrowSprite() => sylvieArrow ??= LoadProjectileArt("SylvieArrow", new Vector2(.84f, .5f)) ?? BuildArrowSprite(true);

        internal static Sprite ArrowStreakSprite()
        {
            if (arrowStreak != null) return arrowStreak;
            var texture = new Texture2D(6, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[6];
            for (int x = 0; x < 6; x++) pixels[x] = new Color32(255, 255, 255, (byte)(70 + x * 35));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            arrowStreak = Sprite.Create(texture, new Rect(0, 0, 6, 1), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            return arrowStreak;
        }

        public static Sprite VeilBoltSprite()
        {
            if (veilBolt != null) return veilBolt;
            veilBolt = LoadProjectileArt("VeilDart", new Vector2(.78f, .5f));
            if (veilBolt != null) return veilBolt;
            const int w = 11, h = 7;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            void Set(int x, int y, Color32 c) { if (x >= 0 && x < w && y >= 0 && y < h) pixels[y * w + x] = c; }
            var rim  = new Color32(78, 22, 128, 240);
            var mid  = new Color32(188, 108, 255, 255);
            var core = new Color32(246, 224, 255, 255);
            // Arcane diamond/sigil bolt pointing +X
            Set(0, 2, rim); Set(0, 4, rim);
            Set(1, 2, mid); Set(1, 3, rim); Set(1, 4, mid);
            Set(2, 1, rim); Set(2, 3, mid); Set(2, 5, rim);
            for (int x = 3; x <= 7; x++) { Set(x, 2, mid); Set(x, 3, core); Set(x, 4, mid); }
            Set(4, 1, rim); Set(5, 1, mid); Set(6, 1, rim);
            Set(4, 5, rim); Set(5, 5, mid); Set(6, 5, rim);
            Set(5, 0, rim); Set(5, 6, rim);
            Set(8, 2, rim); Set(8, 3, core); Set(8, 4, rim);
            Set(9, 3, mid); Set(10, 3, core);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            veilBolt = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.68f, .5f), 100, 0, SpriteMeshType.FullRect);
            return veilBolt;
        }

        public static Sprite SpectralShardSprite()
        {
            if (spectralShard != null) return spectralShard;
            spectralShard = LoadProjectileArt("SpectralShard", new Vector2(.78f, .5f));
            if (spectralShard != null) return spectralShard;
            const int w = 11, h = 7;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            void Set(int x, int y, Color32 c) { if (x >= 0 && x < w && y >= 0 && y < h) pixels[y * w + x] = c; }
            var rim  = new Color32(18, 108, 98, 240);
            var mid  = new Color32(72, 240, 216, 255);
            var core = new Color32(232, 255, 252, 255);
            // Spectral crescent/shard pointing +X
            Set(0, 1, rim); Set(0, 5, rim);
            Set(1, 1, mid); Set(1, 5, mid);
            Set(2, 0, rim); Set(2, 2, mid); Set(2, 4, mid); Set(2, 6, rim);
            Set(3, 1, mid); Set(3, 3, rim); Set(3, 5, mid);
            for (int x = 4; x <= 7; x++) { Set(x, 2, mid); Set(x, 3, core); Set(x, 4, mid); }
            Set(5, 1, rim); Set(6, 1, mid); Set(5, 5, rim); Set(6, 5, mid);
            Set(8, 2, rim); Set(8, 3, core); Set(8, 4, rim);
            Set(9, 3, core); Set(10, 3, mid);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            spectralShard = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.68f, .5f), 100, 0, SpriteMeshType.FullRect);
            return spectralShard;
        }
        public static void MotorcycleImpact(Vector3 position,Vector2 direction,DarklightMotorcycleImpact kind)
        {
            var game=DarklightCampaign.Instance;var lab=DarklightCombatLab.Instance;if(game==null||lab==null)return;
            DarklightCombatImpacts.EmitMotorcycle(position,direction,kind);
            lab.WorldCamera.GetComponent<DarklightLabCamera>()?.Impulse(game.ReducedFlashes?1:2);
        }
        public static void Transformation(Vector3 position,int form,bool release,Color? effectTint=null)
        {
            var game=DarklightCampaign.Instance;if(game==null||game.ReducedFlashes||game.extras?.Length<=5)return;
            Color color=effectTint??(form==3?new Color(.95f,.96f,1):form==2?new Color(.65f,.22f,1):new Color(.95f,.12f,.24f));
            for(int i=0;i<12;i++)
            {
                Vector2 radial=Quaternion.Euler(0,0,i*30)*Vector2.up;
                var fx=Create(game.extras[5],game.pixelMaterial,position+Vector3.up*.65f+(Vector3)(radial*(release?.2f:.8f)),.12f,release?.38f:.3f,color);
                fx.drift=radial*(release?2.6f:-2.2f);
            }
        }
        public static void Echo(SpriteRenderer source,float duration)
        {
            if(source==null||DarklightCampaign.Instance?.ReducedFlashes==true)return;
            Color tint=new Color(.8f,.2f,.35f);tint.a=.28f;
            var fx=Create(source.sprite,source.sharedMaterial,source.transform.position,0,duration,tint);
            fx.transform.localScale=source.transform.lossyScale;fx.art.flipX=source.flipX;fx.art.sortingOrder=source.sortingOrder-1;
            source.GetPropertyBlock(echoBlock);echoBlock.SetFloat("_ResonanceTint",1);fx.art.SetPropertyBlock(echoBlock);
        }
        static DarklightCombatFX Create(Sprite sprite,Material material,Vector3 position,float height,float duration,Color color)
        {
            DarklightCombatFX fx=null;int active=0;
            for(int i=pool.Count-1;i>=0;i--){if(pool[i]==null){pool.RemoveAt(i);continue;}if(!pool[i].gameObject.activeSelf)fx=pool[i];else active++;}
            int limit=new[]{12,20,32,48}[DarklightRemaster.QualityLevel];
            if(active>=limit){fx=null;foreach(var item in pool)if(item.gameObject.activeSelf&&(fx==null||item.age/item.life>fx.age/fx.life))fx=item;}
            if(fx==null){var created=new GameObject("EcoDeCombate");if(DarklightCombatLab.Instance!=null)created.transform.SetParent(DarklightCombatLab.Instance.transform,false);fx=created.AddComponent<DarklightCombatFX>();fx.art=created.AddComponent<SpriteRenderer>();fx.block=new MaterialPropertyBlock();pool.Add(fx);}
            var obj=fx.gameObject;obj.transform.position=position;obj.transform.rotation=Quaternion.identity;obj.transform.localScale=Vector3.one;fx.age=0;fx.drift=Vector2.zero;fx.art.flipX=false;fx.art.sprite=sprite;fx.art.sharedMaterial=material;fx.art.sortingOrder=160;
            fx.tint=color;fx.art.color=color;fx.life=duration;
            fx.bulletFlight=fx.bulletImpact=false;fx.flightMap=null;
            DarklightProjectilePresentation.Clear(fx.art);
            fx.block.Clear();fx.block.SetFloat("_ResonanceTint",1);fx.art.SetPropertyBlock(fx.block);
            if(height>0)obj.transform.localScale=Vector3.one*height/sprite.bounds.size.y;obj.SetActive(true);return fx;
        }
        void Update()
        {
            float dt=DarklightCombatLab.Instance?.CombatDelta??Time.deltaTime;if(dt<=0)return;
            if(bulletFlight)
            {
                if(DarklightCampaign.Instance?.Map!=flightMap){gameObject.SetActive(false);return;}
                age+=dt;
                transform.position=Vector3.Lerp(flightStart,flightEnd,Mathf.Clamp01(age/life));
                if(age>=life)
                {
                    if(bulletImpact && !DarklightPixelFXBank.Play("hit-spark",flightEnd,new Color(1f,.86f,.58f),.72f,0f,902))
                        DarklightPixelContactBurst.TryEmit(flightEnd,false);
                    gameObject.SetActive(false);
                }
                return;
            }
            age+=dt;transform.position+=(Vector3)(drift*dt);art.color=new Color(tint.r,tint.g,tint.b,tint.a*(1-age/life));
            if(age>=life)gameObject.SetActive(false);
        }
    }
}
