"""The seven signs of the old ones. Each a list of strokes in a square of 1 by 1, y up; the models and the icons use the same list."""
import math
def arc(cx, cy, r, a0, a1, n=14): return [(cx + math.cos(math.radians(a0 + (a1 - a0) * i / n)) * r, cy + math.sin(math.radians(a0 + (a1 - a0) * i / n)) * r) for i in range(n + 1)]
SIGNS = [
 [arc(.5, .60, .30, -30, 210), [(.5, .12), (.5, .60)]],                                            # home: a sky over somebody who stands
 [arc(.5, .5, .36, 90, 270), arc(.5, .5, .16, 90, 270), [(.70, .14), (.70, .86)]],                 # a hand on the rock
 [[(.14, .2), (.5, .82), (.86, .2)], arc(.5, .36, .10, 0, 360)],                                   # the way
 [arc(.5, .5, .36, 0, 360, 22), [(.5, .02), (.5, .32)], [(.5, .68), (.5, .98)]],                   # the door
 [arc(.5, .74, .16, 0, 360), [(.5, .58), (.5, .06)], [(.22, .30), (.78, .30)]],                    # a light that is held up
 [arc(.28, .5, .22, 0, 360), arc(.72, .5, .22, 0, 360), [(.5, .5), (.5, .06)]],                    # two peoples, one root
 [arc(.5, .30, .30, 0, 180), arc(.5, .30, .14, 0, 180), [(.06, .14), (.94, .14)], [(.5, .72), (.5, .96)]], # a shore in the evening
]
