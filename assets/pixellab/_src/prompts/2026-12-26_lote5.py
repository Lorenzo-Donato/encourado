import sys,re,json; sys.path.insert(0,'tools')
from pixellab import Client
c=Client(); out={}
def go(k,t,a):
    r=c.call(t,a); m=re.search(r"[0-9a-f]{8}-[0-9a-f-]{27}",r); out[k]=[t,m.group(0) if m else None]; print(k,r[:220].replace("\n"," | "),flush=True)
front=", standing on all fours, body and head facing straight toward the viewer, symmetrical front view, low top-down game camera, dark black outline, dark gothic folk horror pixel art sprite, light from upper left"
S={
"caititu":(64,"Drought-starved collared peccary (caititu, Pecari tajacu) monster of the Brazilian Caatinga: bristly grey-brown wild pig with a pale cream collar band across the shoulders, large wedge head with flat round snout, short sharp white downward tusks, small glowing ember eyes, visible ribs, raised spiky back mane, thin legs with small hooves"+front),
"peba":(64,"Giant yellow armadillo (tatu-peba, Euphractus sexcinctus) monster of the Brazilian Caatinga: low wide domed carapace of ochre-brown bony bands with sparse pale hairs, flat triangular armored head shield, small ears, long digging claws on front feet, ember eyes"+front),
"boi":(96,"Undead drought ox, dried carcass of a Brazilian curraleiro cow walking on four legs: huge bleached cattle skull head with wide lyre horns, reddish-brown hide stretched thin and torn over exposed ribs, bony shoulders, hooves, an old rusty cattle bell on a leather collar, ember glow in the eye sockets"+front),
"carcara":(64,"Crested caracara bird of prey (carcara, Caracara plancus) of the Brazilian sertao, menacing: flying with both wings spread wide, black cap crest, bare red-orange face, hooked pale blue-grey beak, white throat with fine dark bars, dark brown body, yellow legs with talons stretched forward, white wing patches, body facing straight toward the viewer, symmetrical front view, low top-down game camera, dark black outline, dark gothic folk horror pixel art sprite"),
}
for k,(s,d) in S.items(): go(k,"create_image_pro_flash",{"description":d,"width":s,"height":s})
go("xique","create_character",{"name":"Xique-xique vivo","size":60,"mode":"v3","view":"low top-down","description":"Walking cactus monster made of a xique-xique cactus from the Brazilian Caatinga: several thick ribbed grey-green columnar cactus branches curving upward like a candelabrum form its head and shoulders, long pale spines all over, two cactus branch arms, gnarled root legs with dry earth, a dark hollow mouth with glowing ember eyes in the central trunk, small pink-white flower on top"})
go("titulo","create_image_pro_flash",{"no_background":False,"width":256,"height":144,"description":"Title screen background of a dark folk horror game in the Brazilian sertao at blood-red dusk, brazilian cordel woodcut mood: enormous pale orange setting sun low behind a flat-topped rocky hill (serrote), layered dark silhouettes of tall mandacaru cactus with candelabrum arms, leafless white-branched caatinga trees, a tiny abandoned wattle-and-daub house (casa de taipa) with clay roof on the right, a stick fence, a cattle skull on cracked dry earth in the foreground, wide empty sky on the upper left, no people, no text"})
P=[("juazeiro","juazeiro tree of the Brazilian Caatinga, dense rounded dark green crown on a short twisted trunk, the only green tree in the drought",112,112),
("carro","old abandoned brazilian ox cart (carro de boi), heavy solid wooden disc wheels, weathered grey-brown planks and stick side rails, broken",112,72),
("coroa","coroa-de-frade melon cactus (Melocactus): small round ribbed green ball with spines and a red woolly cap on top",32,32),
("macambira","macambira ground bromeliad, rosette of long spiny reddish-green sword leaves, dry tips",48,40),
("varas","section of rustic stick fence (cerca de varas) of irregular vertical dry branches tied together, rural northeastern Brazil, front view",96,48),
("taipa","small abandoned wattle-and-daub house (casa de taipa) of the Brazilian sertao, cracked red clay walls showing the stick lattice, faded clay tile roof, dark wooden door and one window",160,136),
("cruz","small wooden roadside grave cross (santa cruz de estrada) with faded cloth ribbons and small stones piled at the base, Brazilian sertao",36,52)]
for k,d,w,h in P: go(k,"create_map_object",{"description":d,"width":w,"height":h,"view":"low top-down","shading":"detailed shading","detail":"high detail","outline":"single color outline"})
json.dump(out,open(sys.argv[1],"w"),indent=1)
