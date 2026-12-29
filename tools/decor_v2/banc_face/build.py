# Banc de bois et fonte vu de face : lattes chaudes, joues de fonte a volutes, une rosace au milieu du dossier. Assise a 19 px.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=112, palette='decor')
from commun_banc import banc
banc(); sk.render(); sk.done('banc_face')
