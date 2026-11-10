using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class PrismHubBuilder
    {
        static readonly string[] BossNames={"ПРИЗМЕННЫЙ ГОЛЕМ","КРИСТАЛЬНАЯ АРАХНА","ГРОЗОВАЯ ВИВЕРНА","ПЕПЕЛЬНЫЙ ТИТАН","АСТРАЛЬНЫЙ ОЛЕНЬ","ПОВЕЛИТЕЛЬ ТЕНЕЙ","СОЛНЕЧНЫЙ ЛЕВ","ЛЕДЯНОЙ СТРАЖ"};
        static readonly string[] BossColors={"Lime","Cyan","Violet","Orange","Mint","Magenta","Gold","Ice"};

        static void BuildTraining()
        {
            BuildBossProjections();
            var r=G(null,"BossTrainingStation");
            B(r,"Studded navy foundation","Ink",new Vector3(0,.14f,0),new Vector3(4.8f,.28f,4.8f),solid:true);
            B(r,"Pink stepped base","Magenta",new Vector3(0,.38f,0),new Vector3(4.4f,.2f,4.4f));
            B(r,"Cobalt collection plinth","Blue",new Vector3(0,.63f,0),new Vector3(3.9f,.3f,3.9f),solid:true);
            B(r,"White display lip","White",new Vector3(0,.83f,0),new Vector3(4.2f,.12f,4.2f));
            B(r,"Dark projection receiver","Indigo",new Vector3(0,.92f,0),new Vector3(3.7f,.06f,3.7f));
            foreach(float side in new[]{-1f,1f})
            {
                Glow(r,"Luminous side frame","Cyan",new Vector3(side*2.23f,.49f,0),new Vector3(.1f,.16f,4.1f),power:1.1f);
                Glow(r,"Front light line","Pink",new Vector3(0,.49f,side*2.23f),new Vector3(4.1f,.16f,.1f),power:1.1f);
                foreach(float z in new[]{-1.8f,1.8f})
                {
                    B(r,"Stud corner bollard","Gold",new Vector3(side*1.8f,1, z),new Vector3(.32f,.55f,.32f));
                    Glow(r,"Projection corner beacon","Cyan",new Vector3(side*1.8f,1.34f,z),new Vector3(.18f,.25f,.18f),power:1.3f);
                }
            }
            B(r,"Individual stat display panel","Ink",new Vector3(0,.64f,-2.04f),new Vector3(3.5f,.59f,.16f));
            Label(r,"Upgrade level reserved","УР. —",new Vector3(-1,.7f,-2.15f),.22f,"Yellow");
            Label(r,"Reward per hit reserved","ГНИЛЬ / УДАР: —",new Vector3(.6f,.7f,-2.15f),.15f,"Mint");
            // The player stands in front of the creature; no dispenser or passive-income collector.
            B(r,"Generous training mat","Indigo",new Vector3(0,.06f,-4.1f),new Vector3(3.8f,.12f,3.3f));
            foreach(float x in new[]{-1.87f,1.87f})Glow(r,"Training position side cue","Lime",new Vector3(x,.14f,-4.1f),new Vector3(.07f,.05f,3.3f),power:.7f);
            B(r,"Training arrow stem","White",new Vector3(0,.139f,-4.4f),new Vector3(.3f,.03f,1.1f));
            B(r,"Training arrow diamond","White",new Vector3(0,.142f,-3.65f),new Vector3(.85f,.03f,.85f),new Vector3(0,45,0));
            Anchor(r,"ProjectionAnchor",new Vector3(0,.98f,0));
            Anchor(r,"TrainingStandAnchor",new Vector3(0,.16f,-3.2f));
            Anchor(r,"IndividualUpgradeLabelAnchor",new Vector3(-1,.7f,-2.2f));
            Anchor(r,"RewardPerHitLabelAnchor",new Vector3(.6f,.7f,-2.2f));
            Save(r,"BossTrainingStation");

            r=G(null,"PersonalTrainingCollection");
            B(r,"Collection spine walkway","Lavender",new Vector3(0,.055f,10),new Vector3(2.8f,.11f,43));
            foreach(float z in new[]{-6.5f,5,16.2f})B(r,"Broad cross aisle","Lavender",new Vector3(0,.057f,z),new Vector3(30,.114f,3.3f));
            for(int row=0;row<2;row++)for(int col=0;col<4;col++)
            {
                int i=row*4+col;float x=-10.5f+col*7,z=row*11;
                var slot=G(r,"ProjectionSlot_"+(i+1).ToString("00"));slot.localPosition=new Vector3(x,0,z);
                Place(slot,"BossTrainingStation",Vector3.zero);
                Place(slot,"BossProjection_"+i,new Vector3(0,.98f,0));
                Label(slot,"Boss collectible identity",BossNames[i],new Vector3(0,4.75f,.3f),.24f,"White");
                B(slot,"Floating name plaque","Ink",new Vector3(0,4.75f,.36f),new Vector3(4,.44f,.1f));
                Label(slot,"Individual slot number",(i+1).ToString("00"),new Vector3(0,.34f,-2.43f),.21f,"White");
                Spark(slot,"Projection training aura",BossColors[i],new Vector3(0,2.1f,0),1.6f,8);
                Anchor(slot,"SlotIdentityAnchor",new Vector3(0,.2f,-5.6f));
            }
            for(int row=0;row<2;row++)for(int col=0;col<4;col++)
            {
                int i=row*4+col+9;var site=G(r,"ExpansionSlot_"+i.ToString("00"));site.localPosition=new Vector3(-10.5f+col*7,0,22+row*7);
                B(site,"Reserved collection footprint","Indigo",new Vector3(0,.08f,0),new Vector3(4.8f,.16f,4.8f));
                B(site,"Unopened field","Leaf",new Vector3(0,.18f,0),new Vector3(4.4f,.05f,4.4f));
                foreach(float side in new[]{-1f,1f})
                {
                    Glow(site,"Future golden corner","Gold",new Vector3(side*2.12f,.25f,-2.12f),new Vector3(.36f,.15f,.36f),power:.5f);
                    Glow(site,"Future pink corner","Pink",new Vector3(side*2.12f,.25f,2.12f),new Vector3(.36f,.15f,.36f),power:.5f);
                }
                B(site,"Expansion lock plate","Ink",new Vector3(0,.6f,-1.8f),new Vector3(1.7f,.6f,.14f));
                Label(site,"Future slot number","СЛОТ "+i,new Vector3(0,.65f,-1.9f),.23f,"Gold");
                Anchor(site,"FutureProjectionAnchor",new Vector3(0,.98f,0));
            }
            foreach(float x in new[]{-15.4f,15.4f})
            {
                if(x<0)
                {
                    B(r,"West wall before bridge opening","Indigo",new Vector3(x,.55f,-10.7f),new Vector3(.45f,1.1f,2),solid:true);
                    B(r,"West wall beyond bridge opening","Indigo",new Vector3(x,.55f,15.7f),new Vector3(.45f,1.1f,36.6f),solid:true);
                }
                else B(r,"East collection boundary","Indigo",new Vector3(x,.55f,11),new Vector3(.45f,1.1f,46),solid:true);
                for(int i=0;i<7;i++)
                {
                    float z=-10+i*7;if(x<0&&z>-10&&z<-2)continue;
                    B(r,"Pink boundary post","Purple",new Vector3(x,1.05f,z),new Vector3(.65f,2.1f,.65f));
                    Glow(r,"Golden boundary crown","Gold",new Vector3(x,2.23f,z),Vector3.one*.4f,new Vector3(0,0,45),.8f);
                    if(i%2==0)Place(r,"NeonCrystalPlanter",new Vector3(x+(x<0?1:-1),0,z+2),0,.6f);
                }
            }
            B(r,"Rear expansion wall","Indigo",new Vector3(0,.6f,34),new Vector3(31,1.2f,.5f),solid:true);
            Glow(r,"Back wall pink sign strip","Pink",new Vector3(0,1.26f,34),new Vector3(30,.13f,.45f),power:.7f);
            foreach(float x in new[]{-4.2f,4.2f})
            {
                B(r,"Collection entry tower","Violet",new Vector3(x,2.7f,-11),new Vector3(.9f,5.4f,.9f),solid:true);
                Glow(r,"Entry tower light pipe","Cyan",new Vector3(x,2.8f,-11.5f),new Vector3(.18f,4.8f,.08f),power:1);
                B(r,"Gold tower crest","Gold",new Vector3(x,5.7f,-11),new Vector3(1.3f,.45f,1.3f));
            }
            B(r,"Training collection title body","Indigo",new Vector3(0,5.35f,-11),new Vector3(9.7f,1.25f,.5f));
            Glow(r,"Training collection title hot pink top","Pink",new Vector3(0,6.05f,-11),new Vector3(10.1f,.16f,.55f),power:.9f);
            Label(r,"Training collection title","КОЛЛЕКЦИЯ БОССОВ",new Vector3(0,5.45f,-11.3f),.55f,"White");
            Label(r,"Training rule identity","ТРЕНИРУЙСЯ • ГНИЛЬ ЗА УДАР",new Vector3(0,4.91f,-11.3f),.23f,"Lime");
            var bridgeSign=G(r,"Bridge-facing training destination");bridgeSign.localPosition=new Vector3(-15,0,-6.5f);bridgeSign.localRotation=Quaternion.Euler(0,90,0);
            B(bridgeSign,"Training sign panel","Indigo",new Vector3(0,4,0),new Vector3(6.5f,1.25f,.25f));
            Label(bridgeSign,"Training sign","ЗАЛ ПРОЕКЦИЙ",new Vector3(0,4.15f,-.15f),.49f,"White");
            Label(bridgeSign,"Training promise","ТВОЯ СИЛА • ТВОЯ КОЛЛЕКЦИЯ",new Vector3(0,3.63f,-.16f),.19f,"Cyan");
            B(r,"Expansion banner","Ink",new Vector3(0,3.5f,33.7f),new Vector3(10,1,.25f));
            Label(r,"Expansion title","ЕЩЁ 8 МЕСТ ДЛЯ БОССОВ",new Vector3(0,3.57f,33.53f),.42f,"Yellow");
            Anchor(r,"PersonalBaseOwnerAnchor",new Vector3(0,.2f,-8));
            Anchor(r,"BaseExpansionAnchor",new Vector3(0,.2f,18));
            Save(r,"PersonalTrainingCollection");
        }

        static void BuildBossProjections()
        {
            for(int type=0;type<8;type++)
            {
                var r=G(null,"BossProjection_"+type);string color=BossColors[type];
                if(type==1)
                {
                    B(r,"Arachnid crystalline body","Indigo",new Vector3(0,1.35f,.2f),new Vector3(1.6f,.95f,1.9f),new Vector3(0,20,0));
                    Glow(r,"Arachnid cyan abdomen",color,new Vector3(0,1.8f,.6f),new Vector3(1.05f,1.05f,1.05f),new Vector3(0,25,35),.65f);
                    B(r,"Spider square face","White",new Vector3(0,1.36f,-.85f),new Vector3(.95f,.68f,.48f));
                    foreach(float side in new[]{-1f,1f})for(int i=0;i<4;i++)
                    {
                        var knee=new Vector3(side*(1.6f+i*.19f),1.2f+(i%2)*.35f,-1.3f+i*.85f);
                        Ray(r,"Arachnid violet upper leg","Violet",new Vector3(side*.6f,1.4f,-.6f+i*.5f),knee,.2f);
                        Ray(r,"Arachnid cyan pointed foot",color,knee,new Vector3(knee.x+side*.32f,.06f,knee.z-.18f),.14f);
                    }
                    foreach(float x in new[]{-.3f,0,.3f})Glow(r,"Spider hot eyes","Rose",new Vector3(x,1.5f,-1.11f),Vector3.one*.15f,power:1.5f);
                }
                else if(type==2)
                {
                    B(r,"Wyvern dark torso","Indigo",new Vector3(0,1.5f,0),new Vector3(.95f,1.6f,1.1f));
                    B(r,"Wyvern angular neck",color,new Vector3(0,2.45f,-.25f),new Vector3(.65f,1.1f,.7f),new Vector3(-20,0,0));
                    B(r,"Wyvern snout","Cyan",new Vector3(0,2.9f,-.75f),new Vector3(.7f,.55f,1.05f));
                    foreach(float side in new[]{-1f,1f})
                    {
                        for(int wing=0;wing<3;wing++)B(r,"Stepped wyvern wing",wing%2==0?color:"Sky",new Vector3(side*(.85f+wing*.62f),2.35f+wing*.22f,.25f+wing*.15f),new Vector3(.85f,.2f,2.25f-wing*.6f),new Vector3(0,side*25,side*20));
                        B(r,"Wyvern powerful foot","Ice",new Vector3(side*.44f,.35f,-.4f),new Vector3(.45f,.65f,.8f));
                        Glow(r,"Wyvern eye","Magenta",new Vector3(side*.37f,3,-.97f),Vector3.one*.14f,power:1.5f);
                        B(r,"Wyvern crown horn","White",new Vector3(side*.3f,3.4f,-.45f),new Vector3(.15f,.6f,.16f),new Vector3(-15,0,-side*20));
                    }
                    Ray(r,"Long wyvern tail",color,new Vector3(0,1.1f,.5f),new Vector3(.8f,.3f,1.7f),.3f);
                }
                else if(type==4)
                {
                    B(r,"Stag body","Teal",new Vector3(0,1.2f,.35f),new Vector3(.85f,1,1.6f));
                    B(r,"Stag long neck",color,new Vector3(0,2,-.3f),new Vector3(.5f,1.4f,.55f));
                    B(r,"Stag cubical head","Ice",new Vector3(0,2.75f,-.5f),new Vector3(.7f,.7f,.9f));
                    foreach(float side in new[]{-1f,1f})
                    {
                        foreach(float z in new[]{-.2f,1f})B(r,"Stag slender leg",color,new Vector3(side*.3f,.45f,z),new Vector3(.22f,.9f,.22f));
                        Ray(r,"Stag main antler","Gold",new Vector3(side*.2f,2.9f,-.4f),new Vector3(side*1.25f,3.9f,-.2f),.15f);
                        for(int i=0;i<3;i++)Ray(r,"Antler branching tine","Ice",new Vector3(side*(.45f+i*.28f),3.15f+i*.25f,-.3f),new Vector3(side*(.55f+i*.4f),3.65f+i*.25f,-.5f),.11f);
                        Glow(r,"Stag magical eye","Cyan",new Vector3(side*.37f,2.8f,-.75f),Vector3.one*.12f,power:1.5f);
                    }
                }
                else if(type==6)
                {
                    B(r,"Lion powerful body","Orange",new Vector3(0,1.2f,.3f),new Vector3(1.35f,1.25f,1.8f));
                    B(r,"Square radiant mane","Gold",new Vector3(0,2.05f,-.6f),new Vector3(2.05f,2.05f,.65f),new Vector3(0,0,15));
                    B(r,"Lion face","Tan",new Vector3(0,2.1f,-1.05f),new Vector3(1.2f,1.25f,.5f));
                    B(r,"Lion muzzle","White",new Vector3(0,1.85f,-1.36f),new Vector3(.8f,.5f,.25f));
                    B(r,"Lion ink nose","Ink",new Vector3(0,2,-1.53f),new Vector3(.28f,.18f,.15f));
                    foreach(float side in new[]{-1f,1f})
                    {
                        foreach(float z in new[]{-.25f,.95f})B(r,"Lion oversized paw","Gold",new Vector3(side*.5f,.35f,z),new Vector3(.5f,.7f,.65f));
                        B(r,"Lion ear","Orange",new Vector3(side*.7f,3,-.65f),new Vector3(.35f,.5f,.35f));
                        Glow(r,"Lion violet eye","Magenta",new Vector3(side*.33f,2.3f,-1.33f),Vector3.one*.16f,power:1.4f);
                    }
                    Ray(r,"Lion tail","Orange",new Vector3(0,1.25f,1.1f),new Vector3(.6f,2,1.8f),.18f);
                    Glow(r,"Lion solar tail gem","Gold",new Vector3(.6f,2,1.8f),Vector3.one*.4f,new Vector3(0,0,45),1);
                }
                else
                {
                    string dark=type==3?"Ink":type==5?"Indigo":type==7?"Blue":"Emerald";
                    B(r,"Boss core torso",color,new Vector3(0,1.8f,0),new Vector3(1.4f,1.55f,.85f));
                    B(r,"Deep boss waist",dark,new Vector3(0,1,0),new Vector3(.95f,.45f,.7f));
                    B(r,"Boss cubical head",type==7?"White":dark,new Vector3(0,2.95f,0),new Vector3(.94f,.88f,.8f));
                    B(r,"Contrasting face plate",color,new Vector3(0,2.95f,-.44f),new Vector3(.72f,.6f,.1f));
                    foreach(float side in new[]{-1f,1f})
                    {
                        B(r,"Armour shoulder",dark,new Vector3(side*.95f,2.2f,0),new Vector3(.65f,.7f,.9f));
                        B(r,"Giant collectible fist",color,new Vector3(side*1.22f,1.3f,-.25f),new Vector3(.68f,.9f,.8f),new Vector3(0,0,-side*12));
                        B(r,"Boss leg",dark,new Vector3(side*.4f,.5f,0),new Vector3(.55f,1,.65f));
                        B(r,"Bright boss foot",color,new Vector3(side*.4f,.15f,-.2f),new Vector3(.65f,.3f,.9f));
                        Glow(r,"Boss bright eye",type==3?"Yellow":"Cyan",new Vector3(side*.23f,3.08f,-.52f),new Vector3(.18f,.13f,.04f),power:1.8f);
                        B(r,"Armour crown horn",type==3?"Orange":"Gold",new Vector3(side*.4f,3.65f,.05f),new Vector3(.22f,.75f,.22f),new Vector3(0,0,-side*15));
                    }
                    Glow(r,"Chest life prism",type==3?"Orange":type==5?"Pink":"Cyan",new Vector3(0,1.85f,-.46f),new Vector3(.55f,.55f,.12f),new Vector3(0,0,45),1.3f);
                    if(type==5)
                    {
                        B(r,"Reaper shoulder cape","Purple",new Vector3(0,2.5f,.5f),new Vector3(2.5f,2.3f,.22f),new Vector3(-12,0,0));
                        Ray(r,"Reaper scythe handle","Gold",new Vector3(1.7f,.1f,0),new Vector3(1.7f,3.8f,0),.16f);
                        B(r,"Reaper long spectral scythe","Pink",new Vector3(.8f,3.85f,0),new Vector3(2.1f,.3f,.25f),new Vector3(0,0,-15));
                        Glow(r,"Scythe sharpened edge","Magenta",new Vector3(.7f,3.65f,-.02f),new Vector3(2,.09f,.28f),new Vector3(0,0,-15),1.4f);
                    }
                    if(type==7)
                    {
                        Ray(r,"Guardian long sword grip","Gold",new Vector3(-1.3f,.3f,-.5f),new Vector3(-1.3f,1,-.5f),.16f);
                        B(r,"Guardian luminous sword","Cyan",new Vector3(-1.3f,2,-.5f),new Vector3(.3f,2,.15f));
                        Glow(r,"Guardian icy edge","Ice",new Vector3(-1.5f,2,-.5f),new Vector3(.07f,2,.16f),power:1.2f);
                    }
                }
                Anchor(r,"CollectibleAppearanceRoot",Vector3.zero);Save(r,"BossProjection_"+type);
            }
        }
    }
}
