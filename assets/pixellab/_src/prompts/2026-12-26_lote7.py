import sys,re,json,time; sys.path.insert(0,'tools')
from pixellab import Client
c=Client(); W=sys.argv[1]; ids={k:v[1] for k,v in json.load(open(W+"/ids6.json")).items()}
def call(t,a):
    for k in range(30):
        try: r=c.call(t,a)
        except Exception as e: r="ERRO "+repr(e)[:150]
        if not re.match(r"ERRO|error",r): return r
        print("  retry",r[:200].replace("\n"," "),flush=True); time.sleep(20)
        if "limit" not in r.lower() and "wait" not in r.lower() and "slot" not in r.lower() and k>2: return r
def idle():
    while "no active" not in call("list_jobs",{}): time.sleep(10)
r=call("create_character",{"name":"xique","mode":"v3","reference_image_url":f"https://api.pixellab.ai/mcp/images/{ids['xique']}/download","view":"low top-down","description":"Living xique-xique cactus creature with a crown of thin ribbed grey-green columns, cattle skull face in the trunk, two crooked cactus arms, gnarled root legs"})
x=re.search(r"[0-9a-f]{8}-[0-9a-f-]{27}",r).group(0); print(r[:120]); json.dump({"xique":["create_character",x]},open(W+"/ids7.json","w")); idle()
A={"caititu":ids["caititu"],"peba":ids["peba"],"boi":ids["boi"],"carcara":ids["carcara"],"xique":x}
clean=". Only the body moves, solid limbs, no slash effect, no motion trail, no glow, facing the same direction the whole time"
M=[("caititu","walk","trots forward quickly, four legs alternating, head low"),("peba","walk","walks forward with short heavy steps, four legs alternating, shell swaying"),("boi","walk","walks forward heavily, four legs alternating, head swaying"),("carcara","walk","flies in place flapping both wings in a full wingbeat, legs tucked"),("xique","walk","shambles forward on its root legs, legs alternating, branches swaying"),
("caititu","light","lowers its head, then lunges forward and thrusts its tusks upward, then settles back"),("peba","light","tucks its head behind the shell, then rams forward with its whole body, then steps back"),("boi","light","rears up lifting its head and front hooves high, then slams the horns and hooves down in front, then recovers"),("carcara","light","raises its wings high, then dives forward with both talons stretched out, then rises back"),("xique","light","leans back pulling its arms in, then thrusts its body and arms forward shooting thorns, then settles")]
for k,n,d in M:
    r=call("animate_character",{"character_id":A[k],"mode":"pixminimax","frame_count":8,"animation_name":n,"action_description":d+clean,"keep_first_frame":False,"directions":["south","south-east","east","north-east","north","north-west","west","south-west"]})
    print(k,n,(re.findall(r"cost:.*",r) or [r[:200]])[0],flush=True); idle()
print("FIM",flush=True)
