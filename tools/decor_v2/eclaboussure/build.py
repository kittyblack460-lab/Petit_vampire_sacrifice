# Impact d'une goutte d'eau, couronne en 6 images (pied a 22 px du bas).
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
from couronne import couronne
couronne('eclaboussure', 'eau2', 'eau3', 'eau4', 'white')
