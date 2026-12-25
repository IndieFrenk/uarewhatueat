using UnityEngine;

// I modelli esterni hanno una sola mesh per materiale. I volumi separati lasciano
// libero il varco pedonale e seguono le pose dei generatori anche nella scena cotta.
static class StreetFurniture
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += Build;

    static void Build()
    {
        if (!GameObject.Find("Area giocabile")) return;
        var root = new GameObject("Arredi del marciapiede").transform;
        void Box(string name, float x, float z, float w, float h, float d, float yaw=0, float y=0)
        {
            var t = WorldBuilder.Group(name,root);
            t.SetPositionAndRotation(new Vector3(x,y+h*.5f,z),Quaternion.Euler(0,yaw,0));
            t.gameObject.AddComponent<BoxCollider>().size=new Vector3(w,h,d);
        }
        void Table(float x,float z,float yaw,float y=0) => Box("Tavolino",x,z,.75f,.74f,.75f,yaw,y);
        void Chair(float x,float z,float yaw,float y=0) => Box("Sedia",x,z,.53f,.91f,.51f,yaw,y);

        // bottega_nuova.py, bottega_arredo
        if (GameObject.Find("bottega_arredo"))
        {
            Table(1.85f,-1.95f,8);
            Table(4.77f,-1.95f,-12);
            Chair(.94f,-2.02f,190);
            Chair(.94f,-1.13f,185);
            Chair(5.57f,-1.95f,-25);
            Box("Vasi",1.82f,-.95f,1.08f,.75f,.42f);
            Box("Tinozza",2.15f,-1.35f,.42f,.5f,.38f);
            Box("Cartoni",4.125f,-1.025f,.65f,.97f,.55f);
            Box("Cassette",3.95f,-1.55f,.5f,.44f,.4f);
            Box("Bancale",5.4f,-1,.6f,.54f,.6f);
            Box("Vaso",6,-1.4f,.48f,.65f,.48f);
        }

        // laghetto_nuova.py, chiosco_bar ruotato di 180 gradi
        foreach (var door in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
        {
            if (!door.target || door.target!=WorldAnchors.BarSpawn) continue;
            var p=door.transform.position;
            float y=p.y-1.1f;
            Table(p.x+3.3f,p.z+1.75f,8,y);
            Chair(p.x+3.3f,p.z+2.52f,0,y);
            Chair(p.x+3.25f,p.z+1,185,y);
            Table(p.x+1.7f,p.z+2,-10,y);
            Chair(p.x+2.46f,p.z+2,90,y);
            Chair(p.x+.92f,p.z+2.1f,-95,y);
            Box("Congelatore",p.x-1.35f,p.z+.35f,1.2f,1,.6f,0,y);
            Box("Cassa",p.x-2.405f,p.z+.3f,.78f,.69f,.5f,0,y);
            var bulb=WorldBuilder.Lamp(root,p+new Vector3(0,1.43f,.5f),new Color(1,.79f,.54f),2.3f,7);
            bulb.gameObject.AddComponent<StreetLamp>();
            break;
        }
    }
}
