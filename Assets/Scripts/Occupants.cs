using UnityEngine;

[DefaultExecutionOrder(-25)]
public sealed class Occupants:MonoBehaviour {
    RoadGame game;
    RoadTrade trade;
    Journey trip;
    Transform frame,survivor,folding;
    public void Setup(RoadGame g){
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
        person.gameObject.SetActive(true);
        person.localPosition=rear?new Vector3(-.68f,.66f,1.09f):new Vector3(.58f,.72f,2.26f);
        person.localRotation=rear?Quaternion.Euler(0,180,0):Quaternion.identity;
    }
    void LateUpdate(){
        bool aboard=game.passenger=="aboard";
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
