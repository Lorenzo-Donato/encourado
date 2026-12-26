import sys,re,json,time; sys.path.insert(0,'tools')
from pixellab import Client
c=Client(); W=sys.argv[1]; u=json.load(open(W+"/urls5.json")); out={}
def go(k,t,a):
    for n in range(8):
        r=c.call(t,a)
        if "limit" in r.lower() and "error" in r.lower(): time.sleep(20); continue
        break
    m=re.search(r"[0-9a-f]{8}-[0-9a-f-]{27}",r); out[k]=[t,m.group(0) if m else None]; print(k,r[:260].replace("\n"," | "),flush=True)
for k,t,d in (("caititu","bear","Drought-starved collared peccary, bristly grey-brown wild pig with cream collar band, white tusks, ember eyes, thin legs, short tail"),
 ("peba","bear","Giant armadillo with domed ochre banded carapace covering the whole back, armored head shield, long digging claws, thin armored tail"),
 ("boi","horse","Undead drought ox carcass, bleached cattle skull head with wide lyre horns, torn reddish hide over exposed ribs, cattle bell on collar, hooves, long thin tail")):
    go(k,"create_character",{"name":k,"mode":"v3","body_type":"quadruped","template":t,"reference_image_url":u[k],"view":"low top-down","description":d})
go("carcara","create_character",{"name":"carcara","mode":"pro","size":84,"reference_image_url":u["carcara"],"view":"low top-down","description":"Crested caracara bird of prey flying with wings spread, black cap crest, red-orange face, white throat, dark brown body, yellow talons; a bird with two wings and no arms"})
dark=", dark black outline, dark gothic folk horror pixel art, muted dusty colours, light from upper left, low top-down game camera"
go("xique","create_image_pro_flash",{"width":64,"height":64,"style_image":{"url":u["boi"]} if False else None,"description":"Sinister living cactus creature of the Brazilian Caatinga, facing straight toward the viewer, symmetrical: twisted candelabrum xique-xique cactus with many thin ribbed dusty grey-green columns rising like a crown of spikes, very long pale needles, bleached cattle skull half swallowed by the central trunk as its face with ember glow in the eye sockets, two crooked cactus arms, walking on gnarled dry roots"+dark})
go("taipa","create_image_pro_flash",{"width":144,"height":128,"description":"Single abandoned casa de taipa (wattle and daub hut) of the Brazilian sertao, front view: rough hand-smoothed orange-brown mud walls with patches fallen off revealing a lattice of crossed wooden sticks, low sagging roof of old clay barrel tiles, dark open doorway in the middle, one small wooden shutter window"+dark})
go("carro","create_image_pro_flash",{"width":112,"height":72,"description":"Brazilian carro de boi (traditional ox cart), three-quarter side view, empty and abandoned: exactly two big solid wooden plank disc wheels with no spokes, one on each side of a single axle, flat plank bed with a row of vertical stakes (fueiros) on the sides, one long wooden drawbar resting on the ground"+dark})
json.dump(out,open(W+"/ids6.json","w"),indent=1)
