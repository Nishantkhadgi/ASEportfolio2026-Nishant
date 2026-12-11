# AI Programming log


# AI Domain Expert Log (astronomy)

Model: GPT -6 Luna high

## 1. Why use position, rather than brightness, to find nearby stars?

**Question discussed:** Should the app use the `mag` value to find the stars closest to the selected star?

**Response:** No. `mag` tells us how bright a star appears from Earth, not how close it is. To find nearby stars, the app compares their three-dimensional positions. A nearby star can be faint, and a distant star can look bright.

## 2. What do the star IDs and names mean?

**Question discussed:** My app uses `id`, `proper`, `bf`, and `hip` to label stars. What is the difference?

**Response:** `id` identifies a record in the HYG database. `proper` gives a common name when one is available. `bf` contains a Bayer or Flamsteed designation, and `hip` is the star’s Hipparcos catalogue number when it has one. A catalogue label identifies a star, but it isn’t necessarily a common name.

## 3. Why does the CSV have both `ra`/`dec` and `x`/`y`/`z`?

**Question discussed:** What is the difference between these two sets of coordinates?

**Response:** `ra` and `dec` describe a star’s direction on the sky. `x`, `y`, and `z` describe its position in three-dimensional space, including its distance. The chart uses `x`, `y`, and `z` to place stars in the 3D view. Rotating the view doesn’t change the catalogue coordinates.

## 4. Does this chart show the sky as it looks tonight?

**Question discussed:** Can I describe the chart as a live view of the night sky?

**Response:** No. The app displays catalogue positions in 3D; it doesn’t work out which stars are above an observer’s horizon at a particular time and place. The HYG documentation gives the positions a reference epoch and equinox of 2000.0, so the chart isn’t a live sky view.

## 5. Is `dist` the distance from the star I selected?

**Question for review:** Does the CSV’s `dist` value change when I select a different star?

**Response:** No. `dist` is the star’s distance from the Sun. To find the distance from whichever star is currently selected, the app has to compare the two stars’ x, y, and z positions.

## 6. What is the difference between `mag` and `absmag`?

**Question for review:** Why does the CSV include both apparent and absolute magnitude?

**Response:** `mag` describes how bright a star appears from Earth. `absmag` compares stars as if they were all viewed from 10 parsecs away. The values answer different questions: how bright the star looks to us, and how bright it would look at the standard distance.

## 7. What does the `ci` value tell me?

**Question for review:** My star records include a `ci` value. What does it mean?

**Response:** In the HYG data, `ci` is a colour index. It gives a numerical clue about a star’s colour and temperature. It is different from the colour the app draws on screen, which is a visual choice made by the program.

## 8. What does a spectral label such as `G2V` mean?

**Question for review:** How should I read a value like `G2V` in the `spect` column?

**Response:** `G` is the main spectral class, `2` is a subtype within that class, and `V` is the luminosity class for a main-sequence star. The app can use the first letter for broad colour groups, but that leaves out some of the extra detail in the full label.

## 9. Do the star positions change over time in my app?

**Question for review:** Does the star chart update positions using proper motion?

**Response:** No. The app displays the recorded positions from the catalogue. It doesn’t apply `pmra` or `pmdec` to calculate where each star will be at a later date. The fly-to effect changes the view for navigation; it is not a simulation of the stars’ real motion.

## 10. Are all the stars in the chart visible to the naked eye?

**Question for review:** Does appearing in my chart mean a star can be seen from Earth without a telescope?

**Response:** No. The chart displays records from the catalogue, not only stars visible to the naked eye. Visibility depends on apparent brightness and observing conditions, and some catalogue stars are too faint to see without equipment.
