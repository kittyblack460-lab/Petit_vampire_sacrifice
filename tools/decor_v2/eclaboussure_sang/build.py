# Impact d'une goutte de sang, couronne en 6 images (pied a 22 px du bas).
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
from couronne import couronne
couronne('eclaboussure_sang', 'wine', 'red_m', 'red', 'red_l')
