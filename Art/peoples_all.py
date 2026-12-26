"""peoples_all.py [race...]    writes every model of the peoples: five hulls, a gun, a drive, three ground units and four kinds of buildings each."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from peoples_kit import *
for f in ('a', 'b', 'c', 'd'):
    if os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), f'peoples_{f}.py')): __import__('peoples_' + f)
if __name__ == '__main__':
    want = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for n in RACE:
        if not want or n in want: [make(n, k).write() for k in KINDS]
