using System;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class PrismHubBuilder
    {
        static void BuildTerrain()
        {
            var r=G(null,"SimulatorGround");
            float[] widths={54,64,70,74,74,74,74,70,62};
            for(int i=0;i<widths.Length;i++)
            {
                float z=-28+i*8;
                B(r,"Orange island body "+i,"Clay",new Vector3(0,-2.13f,z),new Vector3(widths[i],3.74f,8),solid:true);
                B(r,"Lime stud field "+i,"Lime",new Vector3(0,-.13f,z),new Vector3(widths[i]+.12f,.26f,8),solid:true);
                B(r,"Exposed coral stratum "+i,"Orange",new Vector3(0,-2.4f,z),new Vector3(widths[i]+.05f,.55f,8.05f));
            }
            B(r,"Boss garden solid expansion foundation","Clay",new Vector3(52,-2.12f,23),new Vector3(32,3.76f,46),solid:true);
            B(r,"Boss garden mint grass","Leaf",new Vector3(52,-.12f,23),new Vector3(32.2f,.24f,46.1f),solid:true);
            // The crossing is flat, wide and physically continuous; the glowing channel is decorative.
            B(r,"Canal blue depth","DarkBlue",new Vector3(35,-.2f,20),new Vector3(2.4f,.14f,38));
            Glow(r,"Energy canal","Cyan",new Vector3(35,-.11f,20),new Vector3(1.8f,.04f,38),power:.6f);
            B(r,"Solid connection bridge","Indigo",new Vector3(35,.02f,6),new Vector3(8,.04f,6.8f),solid:true);
            for(int i=0;i<13;i++)B(r,"Bridge stud planks","Lavender",new Vector3(31.4f+i*.6f,.075f,6),new Vector3(.55f,.07f,6.4f));
            foreach(float z in new[]{2.6f,9.4f})
            {
                B(r,"Bridge violet handrail","Violet",new Vector3(35,1.05f,z),new Vector3(8,.15f,.2f),solid:true);
                Glow(r,"Bridge cyan chase strip","Cyan",new Vector3(35,1.16f,z),new Vector3(7.9f,.07f,.13f),power:.7f);
                for(int i=0;i<4;i++)B(r,"Bridge gold bollard","Gold",new Vector3(31.5f+i*2.3f,.65f,z),new Vector3(.28f,1.3f,.28f),solid:true);
            }
            Save(r,"SimulatorGround");

            r=G(null,"SimulatorWalkways");
            // Use one nonoverlapping paving grid for intersections and the plaza.
            for(int x=-22;x<=24;x++)for(int z=-21;z<=23;z++)
            {
                var p=new Vector2(x*1.5f,z*1.5f);if(!PrismPaved(p))continue;
                bool edge=!PrismPaved(p+Vector2.right*1.5f)||!PrismPaved(p-Vector2.right*1.5f)||!PrismPaved(p+Vector2.up*1.5f)||!PrismPaved(p-Vector2.up*1.5f);
                B(r,"Dark purple road foundation","Ink",new Vector3(p.x,.018f,p.y),new Vector3(1.5f,.036f,1.5f));
                B(r,"Raised lavender stud tile",edge?"Indigo":(x+z)%11==0?"Lilac":"Lavender",new Vector3(p.x,.075f,p.y),new Vector3(1.48f,.09f,1.48f));
                if(edge&&(x+z)%4==0)Glow(r,"Wayfinding neon pixels","Cyan",new Vector3(p.x,.127f,p.y),new Vector3(.25f,.024f,.25f),power:.55f);
            }
            Save(r,"SimulatorWalkways");
            BuildStreetKit();BuildLandmark();BuildBackdrop();
        }
        static float Dist(Vector2 p,Vector2 a,Vector2 b){var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude));}
        static bool PrismPaved(Vector2 p)
        {
            float x=p.x,z=p.y;
            if(Mathf.Abs(x)<=11&&Mathf.Abs(z-2)<=11&&Mathf.Abs(x)+Mathf.Abs(z-2)<=17)return true;
            if(Mathf.Abs(x)<=3.5f&&z>=-30&&z<=27)return true;
            if(Mathf.Abs(x-13)<=3&&z>=-13&&z<=25)return true;
            if(Mathf.Abs(x+13)<=3&&z>=-13&&z<=24)return true;
            if(x>=-17&&x<=36&&Mathf.Abs(z-6)<=3)return true;
            if(x>=-27&&x<=27&&Mathf.Abs(z-24)<=3)return true;
            if(Dist(p,new Vector2(-5,-12),new Vector2(-10,-15))<2.5f)return true;
            if(Dist(p,new Vector2(5,-12),new Vector2(10,-15))<2.5f)return true;
            if(Dist(p,new Vector2(-13,10),new Vector2(-19,12))<3)return true;
            return false;
        }

        static void BuildStreetKit()
        {
            var r=G(null,"NeonCrystalPlanter");
            B(r,"Violet block pot","Violet",new Vector3(0,.35f,0),new Vector3(1.8f,.7f,1.8f),solid:true);
            B(r,"Gold upper lip","Gold",new Vector3(0,.76f,0),new Vector3(2,.17f,2));
            B(r,"Deep teal foliage","Emerald",new Vector3(0,1,0),new Vector3(1.75f,.45f,1.75f));
            foreach(float x in new[]{-.5f,.5f})
            {
                B(r,"Large cube flower","Pink",new Vector3(x,1.4f,-.35f),new Vector3(.52f,.22f,.52f));
                Glow(r,"Flower gold core","Gold",new Vector3(x,1.55f,-.35f),Vector3.one*.2f,power:.75f);
            }
            Glow(r,"Growing prism","Cyan",new Vector3(.15f,1.6f,.3f),new Vector3(.38f,1.4f,.38f),new Vector3(0,20,-12),.6f);
            Save(r,"NeonCrystalPlanter");

            r=G(null,"PrismLamp");
            B(r,"Stud base","Indigo",new Vector3(0,.2f,0),new Vector3(.8f,.4f,.8f),solid:true);
            B(r,"Blue post","Blue",new Vector3(0,2.05f,0),new Vector3(.22f,3.7f,.22f));
            B(r,"Gold transverse bracket","Gold",new Vector3(.3f,3.9f,0),new Vector3(.9f,.18f,.18f));
            B(r,"Pink lamp frame","Magenta",new Vector3(.6f,3.6f,0),new Vector3(.8f,1,.8f));
            Glow(r,"Cyan lamp faces","Cyan",new Vector3(.6f,3.6f,-.42f),new Vector3(.55f,.7f,.06f),power:.9f);
            Glow(r,"Gold luminous finial","Gold",new Vector3(.6f,4.3f,0),Vector3.one*.32f,new Vector3(0,0,45),1);
            Save(r,"PrismLamp");

            r=G(null,"SimulatorTree");
            B(r,"Stud woody trunk","Wood",new Vector3(0,1.8f,0),new Vector3(.65f,3.6f,.65f),solid:true);
            Ray(r,"Cubic fork","Brown",new Vector3(0,2.6f,0),new Vector3(1.3f,4.2f,.2f),.4f);
            B(r,"Giant leaf cube","Leaf",new Vector3(-.5f,4.2f,0),new Vector3(3.9f,1.8f,3.2f));
            B(r,"Lime canopy terrace","Lime",new Vector3(.7f,5.2f,.2f),new Vector3(3.2f,1.3f,3.3f));
            B(r,"Sky facing cap","Mint",new Vector3(.3f,5.9f,.15f),new Vector3(2.1f,.35f,2.2f));
            for(int i=0;i<3;i++)B(r,"Candy fruit","Orange",new Vector3(-1.3f+i*.9f,3.9f,-1.7f),Vector3.one*.35f,new Vector3(0,0,20));
            Save(r,"SimulatorTree");

            r=G(null,"CrystalCluster");
            B(r,"Purple crystal rock","Indigo",new Vector3(0,.22f,0),new Vector3(2.3f,.44f,1.8f),new Vector3(0,15,0),true);
            for(int i=0;i<4;i++)
            {
                float h=1.3f+(i%3)*.5f;string c=i%2==0?"Cyan":"Magenta";
                B(r,"Tall cube crystal",c,new Vector3(-.8f+i*.55f,.3f+h/2,(i%2)*.45f),new Vector3(.36f,h,.42f),new Vector3(0,25,-12+i*8));
                Glow(r,"Crystal facet",c,new Vector3(-.8f+i*.55f,h+.35f,(i%2)*.45f),new Vector3(.3f,.3f,.35f),new Vector3(0,25,45),.7f);
            }
            Save(r,"CrystalCluster");

            r=G(null,"PrizeChestDecoration");
            B(r,"Violet toy treasure chest","Violet",new Vector3(0,.7f,0),new Vector3(2.5f,1.4f,1.7f),solid:true);
            B(r,"Pink open lid","Magenta",new Vector3(0,1.9f,.65f),new Vector3(2.6f,.36f,1.85f),new Vector3(-55,0,0));
            foreach(float x in new[]{-.9f,.9f})B(r,"Chest gold bands","Gold",new Vector3(x,.75f,-.89f),new Vector3(.25f,1.5f,.12f));
            B(r,"Chest lock","Yellow",new Vector3(0,.8f,-.95f),new Vector3(.5f,.6f,.2f));
            for(int i=0;i<9;i++)B(r,"Cubic treasure pieces","Gold",new Vector3(-.8f+(i%3)*.7f,1.6f+(i/3)*.15f,-.3f+(i/3)*.3f),new Vector3(.45f,.14f,.45f),new Vector3(0,i*22,0));
            Glow(r,"Treasure aura outline","Pink",new Vector3(0,.03f,0),new Vector3(3.3f,.06f,2.5f),power:.7f);
            Save(r,"PrizeChestDecoration");
        }

        static void BuildLandmark()
        {
            var r=G(null,"PrismTotemCore");
            B(r,"Giant cut violet crystal","Violet",Vector3.zero,new Vector3(1.8f,1.8f,1.8f),new Vector3(25,25,35));
            Glow(r,"Giant cyan heart","Cyan",new Vector3(0,.15f,0),new Vector3(1.35f,2.3f,1.35f),new Vector3(0,0,45),1.7f);
            for(int i=0;i<4;i++)
            {
                float a=i*90*Mathf.Deg2Rad;
                B(r,"Orbiting violet armour","Indigo",new Vector3(Mathf.Sin(a)*1.4f,0,Mathf.Cos(a)*1.4f),new Vector3(.42f,2.8f,.42f),new Vector3(0,i*90,20));
                Glow(r,"Golden orbital cube","Gold",new Vector3(Mathf.Sin(a)*2.1f,.6f,Mathf.Cos(a)*2.1f),Vector3.one*.45f,new Vector3(25,i*45,25),1);
            }
            Idle(r,"TotemCoreRevolution",14,.2f);Save(r,"PrismTotemCore");

            r=G(null,"CentralPrismTotem");
            B(r,"Huge plaza diamond foot","Indigo",new Vector3(0,.18f,0),new Vector3(6.5f,.36f,6.5f),new Vector3(0,45,0),true);
            B(r,"Pink inset stage","Magenta",new Vector3(0,.42f,0),new Vector3(5.5f,.2f,5.5f),new Vector3(0,45,0));
            B(r,"Gold pedestal step","Gold",new Vector3(0,.68f,0),new Vector3(4.1f,.3f,4.1f),new Vector3(0,45,0),true);
            B(r,"Tall violet column","Purple",new Vector3(0,1.8f,0),new Vector3(1.8f,2.2f,1.8f),new Vector3(0,45,0),true);
            foreach(float x in new[]{-1f,1f})foreach(float z in new[]{-1f,1f})Glow(r,"Vertical energy bus","Cyan",new Vector3(x,1.8f,z),new Vector3(.13f,2.5f,.13f),power:1);
            B(r,"White crystal cradle","White",new Vector3(0,3.15f,0),new Vector3(2.8f,.4f,2.8f),new Vector3(0,45,0));
            var holder=G(r,"Core motion anchor");holder.localPosition=new Vector3(0,5.1f,0);Place(holder,"PrismTotemCore",Vector3.zero);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                Glow(r,"Floating gold crown shard","Gold",new Vector3(Mathf.Sin(a)*2.3f,7.5f+(i%2)*.4f,Mathf.Cos(a)*2.3f),new Vector3(.3f,1.4f,.3f),new Vector3(0,i*45,-18),.75f);
                Glow(r,"Plaza burst ray","Cyan",new Vector3(Mathf.Sin(a)*3.1f,.58f,Mathf.Cos(a)*3.1f),new Vector3(.12f,.05f,1.5f),new Vector3(0,i*45,0),.7f);
            }
            Spark(r,"Central active crystal motes","Gold",new Vector3(0,4.8f,0),2.5f,28);
            Save(r,"CentralPrismTotem");

            r=G(null,"PlayerArrivalPad");
            B(r,"Studded spawn diamond","Indigo",new Vector3(0,.06f,0),new Vector3(5,.12f,5),new Vector3(0,45,0));
            B(r,"White compass face","White",new Vector3(0,.14f,0),new Vector3(4.4f,.04f,4.4f),new Vector3(0,45,0));
            B(r,"Ink star diamond","Ink",new Vector3(0,.172f,0),new Vector3(2.7f,.02f,2.7f),new Vector3(0,45,0));
            B(r,"Ink star cross","Ink",new Vector3(0,.184f,0),new Vector3(2.5f,.015f,2.5f));
            Glow(r,"Spawn bright core","Cyan",new Vector3(0,.2f,0),new Vector3(.8f,.025f,.8f),new Vector3(0,45,0),.7f);
            foreach(float side in new[]{-1f,1f})Glow(r,"Arrival corner rune","Magenta",new Vector3(side*3,.13f,0),new Vector3(.28f,.15f,.8f),new Vector3(0,0,45),1.1f);
            Save(r,"PlayerArrivalPad");
        }

        static void BuildBackdrop()
        {
            var r=G(null,"PrismCliffBowl");
            Vector4[] hills={new Vector4(-35,-25,8,12),new Vector4(-39,-10,11,12),new Vector4(-39,7,9,12),new Vector4(-38,24,12,12),
                new Vector4(-28,38,10,16),new Vector4(-12,40,13,15),new Vector4(4,40,10,16),new Vector4(20,39,12,15),new Vector4(33,36,9,12),new Vector4(34,-25,9,14)};
            for(int i=0;i<hills.Length;i++)
            {
                var h=hills[i];var t=G(r,"Stud canyon formation "+i);t.localPosition=new Vector3(h.x,0,h.y);
                B(t,"Coral stud core","Clay",new Vector3(0,h.z*.3f-2,0),new Vector3(h.w,h.z*.6f+4,12),solid:true);
                B(t,"Orange stepped tier","Orange",new Vector3(.6f,h.z*.58f,1),new Vector3(h.w*.8f,h.z*.45f,9),solid:true);
                B(t,"Pink exposed mineral band","Rose",new Vector3(0,h.z*.32f,-6.05f),new Vector3(h.w,.6f,.15f));
                B(t,"Green ledge cap","Leaf",new Vector3(0,h.z*.6f+.12f,0),new Vector3(h.w+.25f,.35f,12.2f));
                B(t,"Lime upper cap","Lime",new Vector3(.6f,h.z*.82f,1),new Vector3(h.w*.82f,.35f,9.2f));
                Place(t,"SimulatorTree",new Vector3(-h.w*.2f,h.z*.83f,1),i*75,.8f+(i%3)*.15f);
                Place(t,"CrystalCluster",new Vector3(h.w*.25f,h.z*.61f,-3.2f),i*37,.8f);
            }
            Save(r,"PrismCliffBowl");

            r=G(null,"PrismStreetDressing");
            Vector3[] trees={new Vector3(-29,0,-21),new Vector3(28,0,-18),new Vector3(-31,0,0),new Vector3(30,0,15),new Vector3(-31,0,26),new Vector3(26,0,35),new Vector3(-15,0,33),new Vector3(12,0,34)};
            for(int i=0;i<trees.Length;i++)Place(r,"SimulatorTree",trees[i],i*75,.7f+(i%2)*.2f);
            foreach(float side in new[]{-1f,1f})
            {
                Place(r,"NeonCrystalPlanter",new Vector3(side*18,0,-13),side<0?0:180);
                Place(r,"NeonCrystalPlanter",new Vector3(side*12,0,15),side<0?0:180);
                Place(r,"CrystalCluster",new Vector3(side*25,0,-13),side*20,1.15f);
                Place(r,"CrystalCluster",new Vector3(side*7,0,19),side*45,.9f);
                Place(r,"PrismLamp",new Vector3(side*7.5f,0,-24),side<0?0:180);
                Place(r,"PrismLamp",new Vector3(side*29,0,side<0?6.5f:12),side<0?0:180);
                Place(r,"PrismLamp",new Vector3(side*17,0,21),side<0?0:180);
                Place(r,"PrizeChestDecoration",new Vector3(side*8.5f,0,-14.5f),side*15,1.1f);
            }
            // Small repeated blocks sell the simulator scale without adding colliders or scripts.
            for(int i=0;i<24;i++)
            {
                float a=(i*15+7)*Mathf.Deg2Rad;var at=new Vector3(Mathf.Sin(a)*10.5f,0,2+Mathf.Cos(a)*10.5f);
                if(Mathf.Abs(at.x)<5||Mathf.Abs(at.z-6)<4)continue;
                for(int n=0;n<3;n++)
                {
                    B(r,"Tiny grass voxel","Emerald",at+new Vector3(n*.18f,.25f,0),new Vector3(.14f,.5f+n*.11f,.14f));
                    B(r,"Candy square blossom",n%2==0?"Pink":"Yellow",at+new Vector3(n*.3f,.6f,.25f),new Vector3(.28f,.15f,.28f));
                }
            }
            foreach(float z in new[]{-7f,16f})
            {
                float span=z<0?16:10;
                foreach(float x in new[]{-span,span})B(r,"Carnival string pole","Indigo",new Vector3(x,3.3f,z),new Vector3(.15f,6.6f,.15f));
                for(int i=0;i<11;i++)
                {
                    float x=-span+i*(span/5),y=6.4f-Mathf.Sin(i*Mathf.PI/10)*.6f;
                    if(i<10)Ray(r,"Suspended dark energy cable","Slate",new Vector3(x,y,z),new Vector3(x+span/5,6.4f-Mathf.Sin((i+1)*Mathf.PI/10)*.6f,z),.04f);
                    B(r,"Festive oversized square pennant",i%3==0?"Pink":i%3==1?"Cyan":"Gold",new Vector3(x,y-.36f,z),new Vector3(.65f,.6f,.05f));
                    Glow(r,"Pennant jewel",i%2==0?"Cyan":"Gold",new Vector3(x,y-.8f,z),Vector3.one*.15f,power:.7f);
                }
            }
            Save(r,"PrismStreetDressing");
        }
    }
}
