# The crew's statue

Makes `Assets/_Project/Resources/CrewStatue.obj`: one continuous body in a front double biceps, about 38,500 triangles.

- `sculpt.py`: the MakeHuman base body, its shape targets and the pose.
- `build.py`: the muscles (painted as outlines on the front and the back), the trunks and the hair.
- `export.py`: thins it out, keeps the shading of the full sculpture and writes the OBJ in metres, with a preview in `e1.png`. The small `.mtl` beside it has to come along: without it Unity merges skin, trunks and hair into one submesh.

Run it outside `Assets`, with Python 3.13: `pip install bpy numpy scipy pillow`, then

    MPFB=<folder with 3dobjs, rigs and targets> python export.py

The folder is `data/mpfb2` from the MPFB2 add-on. The PyPI package `anny` 0.6.2 carries the same files. They are CC0 1.0.

# Minister Thyme's statue

Makes `Assets/_Project/Resources/ThymeStatue.obj`, about 61,000 triangles, in the order bronze, dark bronze, gold, green.

- `sdf.py`: clay as signed distances, which can be melted together and cut.
- `thyme.py`: Minister Thyme in centimetres, with the head, hat and tailcoat of the walking Minister, holding an inspection glass and a sprig of thyme.
- `thyme_export.py`: evens out the surface, thins it and writes the OBJ in metres. It takes about two minutes, and also needs `scikit-image`.

    MPFB=<the same folder> python thyme_export.py

The small `.mtl` has to come along, as for the crew's statue. Three spots were first smoothed in the finished OBJ itself, with the same formulas `thyme.py` has now: the jaw below the ears, the hat band under the brim and the gold collar on the inspection glass. A new run gives the same shape, but not the same points.
