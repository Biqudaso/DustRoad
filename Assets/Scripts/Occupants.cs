using UnityEngine;

[DefaultExecutionOrder(-25)]
public sealed class Occupants:MonoBehaviour {
    RoadGame game;
    RoadTrade trade;
    Journey trip;
    DriveSim drive;
    float alarm;
    Transform frame,survivor,folding;
    public void Setup(RoadGame g){
        drive=g.GetComponent<DriveSim>();
        game=g;trade=g.GetComponent<RoadTrade>();trip=g.GetComponent<Journey>();
        frame=g.car.GetComponent<VehicleMotion>().BodyFrame;
    }
    void Place(Transform person,bool rear){
        if(person.parent!=frame){
            person.SetParent(frame,false);
            var shadow=person.Find("Contact shadow");
            if(shadow)shadow.gameObject.SetActive(false);
            var capsule=person.GetComponent<CapsuleCollider>();
            if(capsule)capsule.enabled=false;
            person.GetComponent<RoadMotion>().passengerSeat=true;
        }
        person.GetComponent<RoadMotion>().passengerAlarm=alarm;
        person.gameObject.SetActive(true);
        person.localPosition=rear?new Vector3(-.68f,.66f,1.09f):new Vector3(.58f,.72f,2.26f);
        person.localRotation=rear?Quaternion.Euler(0,180,0):Quaternion.identity;
    }
    float nextLine;
    int line;
    static readonly string[] quietLines={"上回经过这条路，桥头还守着两个人。","听见屋里有响动，先别急着推门。","那边屋顶上有晾衣绳。以前应该住过一家人。"};
    void Conversation(bool aboard){
        if(!aboard){nextLine=Time.time+8;return;}
        if(!game.driving || Time.time<nextLine || !string.IsNullOrEmpty(game.message))return;
        string words=alarm>.55f?"别停车……我看见有东西在跟。":game.fuel<37?"油表快到底了。下个油站我替你看着路。":Weather.RainAmount>.32f?"雨把车辙冲淡了，希望它们也闻不到我们。":quietLines[line++ % quietLines.Length];
        game.Notice("乘客：「"+words+"」");
        nextLine=Time.time+43f;
    }
    void LateUpdate(){
        alarm=Mathf.MoveTowards(alarm,string.IsNullOrEmpty(drive.Threat)?0:1,Time.deltaTime*(string.IsNullOrEmpty(drive.Threat)?.65f:2.4f));
        bool aboard=game.passenger=="aboard";
        Conversation(aboard || trip.RescuedAboard);
        if(aboard)Place(trade.Rider,false);
        else if(game.passenger=="done")trade.Rider.gameObject.SetActive(false);
        if(trip.RescuedAboard){
            if(!survivor)survivor=game.Model("Person",game.car.position).transform;
            Place(survivor,aboard);
            if(aboard&&!folding){
                folding=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                folding.name="Jump seat";
                var box=folding.GetComponent<Collider>();box.enabled=false;Destroy(box);
                folding.SetParent(frame,false);
                folding.localPosition=new Vector3(-.68f,1.42f,1.04f);
                folding.localScale=new Vector3(.55f,.15f,.51f);
                folding.GetComponent<Renderer>().material.color=new Color(.13f,.16f,.14f);
            }
        }else if(survivor)Destroy(survivor.gameObject);
        if(folding)folding.gameObject.SetActive(aboard&&trip.RescuedAboard);
    }
}
