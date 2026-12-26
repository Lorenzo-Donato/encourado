import sys,re,time,json; sys.path.insert(0,'tools')
from pixellab import Client
c=Client()
def call(t,a):
    for k in range(40):
        try: r=c.call(t,a)
        except Exception as e: r="ERRO: "+repr(e)[:200]
        if not r.startswith("ERRO") : return r
        print("  retry",t,r[:160].replace("\n"," "),flush=True); time.sleep(20)
        if "limit" not in r.lower() and "concurren" not in r.lower() and "slot" not in r.lower() and k>=3: return r
    return r
def idle(maxjobs):
    while True:
        r=call("list_jobs",{}); n=0 if "no active" in r else int(re.search(r"(\d+) job",r).group(1)) if re.search(r"(\d+) job",r) else 0
        if n<=maxjobs: return
        time.sleep(12)
ids={"esf":"73ab5e4c-f0b5-4f66-82c3-4e45e50a0dd5","oss":"1149cb12-448e-46a2-94bb-db2dd16e9f2d","cus":"21dc2d54-8e42-4029-b7b9-ab65229ed041","cas":"de7ddfec-9607-4037-bea6-b91f0137ffb4","P2":"becfcf11-1c9a-4584-bb11-fe07271f7d6d"}
hat="Change only the hat: a brown leather hat with a round dome crown and a short flat horizontal brim about as wide as the shoulders' inner edge, cream stitched star on the front, cream stitching along the brim edge, thin chin strap. Not a helmet. Keep everything else identical."
for k,src in (("P1c","b7579b57-9bfb-421a-9033-3451043e3fd9"),("P3c","8e063b72-32df-4e0a-8019-4438f43f1f3a")):
    r=call("create_character_state",{"character_id":src,"state_name":k,"edit_description":hat}); print(r[:60]); ids[k]=re.search(r"id: ([0-9a-f-]{36})",r).group(1)
json.dump(ids,open("ids.json","w"))
clean=". Only the body moves, solid limbs, no slash effect, no motion trail, no glow, facing the same direction the whole time"
W="walks forward with a heavy menacing stride, legs alternating, arms swinging"
L={"esf":"lunges forward and rakes with one long clawed arm, then pulls back","oss":"raises both massive fists above its head, then slams them down in front, then straightens up","cus":"leans back and inflates its throat, then jerks its head forward and spits with mouth wide open, then settles","cas":"lowers its head behind its shell and rams forward with its body, then steps back"}
H="swings the right clawed hand quickly across in front of the chest, arm fully extended at the peak, then returns to stance"
V="winds up by raising the right clawed fist high behind the head, then slams it down and forward with the whole body, then recovers to stance"
jobs=[(k,"walk",W) for k in ("esf","oss","cus","cas")]+[(k,"light",L[k]) for k in ("esf","oss","cus","cas")]
for k in ("P2","P1c","P3c"): jobs+=[(k,"walk",W),(k,"light",H),(k,"heavy",V)]
for k,n,d in jobs:
    idle(1)
    r=call("animate_character",{"character_id":ids[k],"mode":"pixminimax","frame_count":8,"animation_name":n,"action_description":d+clean,"keep_first_frame":False,
      "directions":["south","south-east","east","north-east","north","north-west","west","south-west"]})
    print(k,n,re.findall(r"cost:.*|ERRO.*",r)[:1],flush=True)
idle(0); print(call("get_balance",{})[:120]); print("FIM")
