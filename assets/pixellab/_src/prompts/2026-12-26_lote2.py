import sys; sys.path.insert(0,'tools')
from pixellab import Client
c=Client()
hat="Replace the wide-brim hat with a small snug leather cap-hat: smooth round dome crown like half a coconut, very short narrow brim turned up all around, thin chin strap. "
print(c.call("create_character_state",{"character_id":"380d9b89-9ff5-4d16-9da2-db7e28938bed","state_name":"P1b","edit_description":hat+"Replace shorts and boots with tight full-length russet leather leggings with cream stitching down to simple leather sandals. Keep everything else."})[:400])
print(c.call("create_character_state",{"character_id":"ddb024a5-f6c1-4474-99ef-3e13f1d1f493","state_name":"P3b","edit_description":hat+"Replace the long coat with a short hip-length torn black leather jacket, no coat tails, thick bone-white stitches sewn across chest and arms. Keep the skull face and red glow."})[:400])
lead="small round-crowned leather hat with short upturned brim and chin strap, hip-length fitted leather jacket (gibao) open over a leather chest guard, tight full-length leather leggings, leather sandals"
G=[("Encourado P1 escala 96",96,f"Tall gaunt supernatural herdsman demon, charcoal-black skin, glowing ember-red eyes. Wears {lead}. Rich russet-brown leather covered in thick cream-white decorative stitching in curls and stars, brass buttons, blood-red neckerchief. Long clawed black hands"),
("Esfomeado v2",56,"Starving drought ghoul monster, emaciated hunched body of pale ash-grey cracked mud skin, visible ribs, huge gaping jaw with crooked teeth, sunken eyes with yellow glints, very long thin arms with bone claws, a few dry thorn twigs growing from its back, bare"),
("Ossada v2",92,"Hulking walking ox carcass monster standing upright, bleached ox skull head with very wide curved horns and red ember eyes, exposed rib cage over dried brown hide, massive bone fists, strips of torn leather hide hanging, huge heavy silhouette"),
("Cuspidor v1",60,"Bloated toad-like humanoid swamp monster of the dry well, warty dull olive-green skin, enormous swollen throat sac glowing sickly yellow-orange, wide mouth dripping dark bile, small eyes, squat body with thin legs, long webbed fingers, bare"),
("Cascudo v1",68,"Stocky humanoid armadillo beast monster, banded ochre-brown armor shell plates over head back and shoulders, both forearms covered by huge shell plates held together in front like a shield, long snout, small black eyes, thick digging claws, bare"),]
for n,s,d in G: print(c.call("create_character",{"description":d,"name":n,"size":s,"mode":"v3","view":"low top-down"})[:130].replace("\n"," | "))
for d in ("south","east"):
    print(c.call("animate_character",{"character_id":"becfcf11-1c9a-4584-bb11-fe07271f7d6d","mode":"pixminimax","frame_count":8,"directions":[d],"animation_name":"heavy_test","action_description":"winds up by raising the right clawed fist high behind the head, then slams it down and forward in a powerful overhead strike, then recovers to stance"})[:500])
