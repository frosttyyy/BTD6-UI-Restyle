# Builds the medallion drawn behind each icon, and for each icon the mask of the pixels
# that are its sprite. Run it after new pictures appear in the screen log's dump folder:
#   python -I tools/medallions.py
# Name icons to remake only their masks: python -I tools/medallions.py MagicBtn CoOpIcon
import os, sys, math, zlib, struct
import numpy as np
from PIL import Image, ImageFilter, ImageDraw

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
dump = r"C:/Program Files (x86)/Steam/steamapps/common/BloonsTD6/UserData/UIRestyle/dump"
out = os.path.join(root, "Resources", "Medallions")

# icons whose disc is not the usual blue: the hues (degrees) that are background there
DISCS = {
    "HomePlayBtn": [(60, 150)], "MilitaryBtn": [(60, 150)], "BTD6Rogue-PlayRogueImage": [(60, 150)],
    "MagicBtn": [(235, 300)], "SupportBtn": [(18, 45)],
    "ContestedTerritoryEventBtn": [(30, 55), (185, 235)],
}
# no disc behind these, so there is nothing to replace
NONE = {"MailBoxBtn", "LegendsBtnFeatureFrontier"}

# Sprites the colour rules cut into because they share a colour with their disc, outlined by
# hand. Points are on a sheet where the icon's top left corner and width are the first two.
PINNED = {
    "MilitaryBtn": ((917, 1220), "975,1300 990,1275 1040,1255 1090,1257 1135,1285 1155,1320 1140,1340 1095,1330 1030,1345 1000,1360 975,1350"),
    "SupportBtn": ((917, 1826), "1000,1830 1030,1825 1050,1850 1080,1850 1085,1885 1090,1920 1130,1950 1170,1975 1165,1995 1135,2000 1130,2050 1080,2065 1010,2065 970,2045 975,1995 945,1975 955,1955 995,1920 1005,1890 995,1865"),
    "ContestedTerritoryEventBtn": ((311, 311), "385,385 400,345 440,328 480,335 510,360 525,410 520,440 545,455 535,485 500,490 505,525 505,550 395,550 395,520 370,490 360,455 385,430"),
    "SandboxBtn": ((311, 1826), "450,1838 525,1850 530,1870 500,1905 480,1950 510,1960 510,1975 525,1970 555,2055 545,2070 400,2112 385,2080 350,1915 360,1905 405,1895 410,1915 445,1955 455,1940 475,1900 445,1870"),
    "AlternateBloonsBtn": ((311, 8), "322,70 345,42 385,42 415,65 420,110 400,150 380,160 340,140 325,105"),
    "VortexEventIcon": ((8, 2129), "25,2330 40,2260 70,2215 130,2180 190,2170 225,2195 235,2240 285,2295 230,2320 120,2350 60,2345"),
}

def pinned(name, size):
    mask = Image.new("L", size, 0)
    if name.replace("(Clone)", "") in PINNED:
        (x0, y0), points = PINNED[name.replace("(Clone)", "")]
        xy = [((float(x) - x0) * size[0] / 288, (float(y) - y0) * size[0] / 288) for x, y in (p.split(",") for p in points.split())]
        ImageDraw.Draw(mask).polygon(xy, fill=255)
    return np.array(mask) > 127

# art in the disc's own colour, outlined as fractions of the picture: it is all sprite
KEPT = {"LegendsBtn": "150,48 232,46 312,105 340,165 338,240 280,310 238,333 142,333 88,300 48,240 42,165 68,105",
        "BossChallenge": "135,75 200,25 250,40 340,90 345,150 355,230 290,300 250,350 160,355 110,290 30,270 30,190 100,130"}

def kept(name, size):
    mask = Image.new("L", size, 0)
    if name in KEPT:
        xy = [(float(x) / 380 * size[0], float(y) / 380 * size[1]) for x, y in (p.split(",") for p in KEPT[name].split())]
        ImageDraw.Draw(mask).polygon(xy, fill=255)
    return np.array(mask) > 127

# icons the colour rules cannot separate: the whole sprite outlined by hand on a 900 wide sheet,
# one shape per "|". These replace the rules above.
HAND = {
    "ModeSelectEasyBtn": "438,108 540,130 650,200 672,232 700,262 728,330 745,435 770,450 773,480 765,560 748,585 700,592 680,625 650,660 690,670 660,700 580,745 500,765 400,770 340,755 282,718 345,665 300,655 250,640 185,620 150,580 140,480 155,350 165,240 180,208 300,150",
    "MilitaryBtn": "108,100 120,88 170,76 195,82 228,245 215,290 260,235 330,170 400,138 512,113 615,153 672,210 712,262 725,305 712,350 700,400 672,445 660,480 700,505 720,535 710,565 680,605 645,622 560,640 500,665 525,700 562,745 500,762 420,768 340,757 290,725 280,690 270,655 230,650 195,620 170,590 158,560 165,545 180,535 170,500 192,480 150,300",
    "MagicBtn": "500,215 715,52 726,60 740,300 752,340 768,420 765,470 745,520 735,540 785,575 790,600 770,630 720,665 690,668 660,650 590,655 550,650 560,680 590,740 500,765 400,768 365,762 380,725 418,690 360,695 300,730 270,750 245,750 225,710 220,683 130,672 88,605 95,580 150,575 140,540 170,527 200,540 260,565 300,580 390,600 320,545 265,515 265,490 285,440 335,425 350,400 355,345 385,300 440,275 395,240 400,228 430,235 408,175 418,165"
        "|100,262 135,245 175,255 190,300 230,320 238,350 225,380 232,405 215,430 175,440 150,455 140,478 100,482 75,462 40,450 10,415 15,385 20,345 10,330 15,305 45,290 75,270"
        "|40,250 65,250 65,276 40,276|210,270 238,270 238,298 210,298|262,375 278,375 278,391 262,391|208,455 222,455 222,469 208,469|165,480 191,480 191,505 165,505|28,480 42,480 42,494 28,494|137,225 148,225 148,236 137,236",
    "SupportBtn": "350,48 375,20 420,15 455,45 465,95 500,65 540,75 558,105 590,98 620,115 630,150 590,220 575,275 592,295 590,328 640,350 700,395 760,440 800,475 798,495 770,515 735,520 730,535 690,545 688,600 675,690 660,705 600,740 500,765 400,770 340,755 300,730 260,700 205,635 195,590 192,530 155,508 135,510 100,488 95,465 140,430 220,385 290,330 295,305 315,285 315,270 290,215 265,155 262,115 290,90 320,95 350,125",
    "CoOpIcon": "88,128 130,115 195,130 200,112 240,135 262,175 268,207 340,215 400,245 425,268 440,270 455,215 500,155 560,115 620,103 695,105 700,70 735,42 750,62 800,38 838,36 845,55 820,90 840,105 835,135 800,150 850,190 885,260 895,330 890,400 860,425 890,470 890,500 860,545 810,565 760,540 720,555 695,550 750,600 778,650 765,685 720,695 665,690 640,700 600,720 540,740 500,748 450,760 390,782 370,772 290,778 230,768 195,730 193,700 225,660 230,650 180,655 125,682 85,665 40,620 25,590 62,545 30,480 8,420 10,370 20,335 60,290 105,265 85,245 88,200 115,180 110,155 85,140",
    "HomeInstaPowersBtn": "88,240 108,215 330,163 368,175 385,200 392,160 405,140 625,82 665,88 682,110 733,325 725,355 685,372 655,380 655,400 712,388 745,400 810,625 800,655 565,725 525,715 515,700 515,720 505,745 265,805 235,795 220,775 170,540 175,515 215,500 150,495 135,475",
    "MapIntermediateBtn": "295,90 320,68 355,68 420,98 428,55 442,45 455,55 465,98 530,68 575,68 598,90 598,140 580,215 550,262 575,360 580,430 565,500 520,540 500,550 465,765 450,778 438,765 390,550 360,530 330,490 312,420 325,345 348,262 312,200 295,140"
        "|18,320 35,295 75,290 112,300 115,260 125,252 140,260 155,298 190,262 222,247 250,258 268,290 265,345 240,385 262,430 300,520 312,570 300,605 270,635 282,815 270,822 260,812 185,655 135,645 100,600 88,520 92,440 70,420 30,375 18,345"
        "|880,320 862,295 822,290 790,300 782,262 770,252 755,262 740,298 708,265 678,248 648,258 635,290 638,345 660,385 630,440 595,520 585,575 595,610 625,635 615,812 628,822 640,812 715,655 765,645 800,600 808,520 805,440 845,415 872,375 882,345",
    "MapBeginnerBtn": "88,325 100,300 135,282 188,272 198,250 232,225 232,150 245,100 265,90 295,105 335,160 360,138 385,138 420,165 440,225 445,300 500,340 560,385 610,450 622,520 610,548 752,765 745,778 730,775 520,650 470,655 420,645 370,610 330,560 260,450 225,445 160,420 110,385 90,350",
    # ".2": the mode screen draws these names with other pictures
    "MilitaryBtn.2": "135,460 122,440 122,340 140,270 180,205 240,165 330,135 400,122 500,122 600,135 665,165 720,215 752,280 772,350 850,385 862,405 855,430 815,445 825,500 832,610 820,645 770,665 725,680 690,668 600,635 500,628 435,628 442,750 430,772 340,790 250,780 170,760 130,720 100,650 85,570 85,490 100,465",
    "MagicBtn.2": "80,260 95,190 150,155 215,148 270,165 330,200 330,120 350,75 400,52 440,42 490,52 530,85 548,130 550,180 530,220 548,250 560,255 640,115 668,95 700,100 715,125 710,150 660,250 700,270 735,290 750,230 795,165 825,162 848,190 840,215 780,300 800,350 805,420 795,460 760,515 720,540 660,550 665,580 785,670 778,685 650,705 575,825 552,820 530,700 482,645 480,660 475,830 465,872 445,878 412,860 405,745 380,740 330,765 270,762 225,740 190,690 185,640 150,620 115,585 98,540 105,515 150,460 215,425 245,440 275,438 300,470 305,505 345,515 395,535 400,500 385,350 345,320 325,250 335,230 300,200 325,270 340,320 320,370 270,410 210,415 160,385 110,340 85,300",
    "ApopalypseBtn": "450,55 530,62 605,95 665,148 712,215 740,290 752,370 746,440 722,525 685,600 640,662 575,725 530,752 535,765 532,830 505,850 450,845 420,815 408,775 432,752 370,718 300,668 235,595 185,520 148,440 130,370 135,290 165,210 225,135 300,82 380,60",
    "ReverseBtn": "200,450 215,430 290,368 370,312 385,314 397,335 408,450 407,560 400,612 390,618 370,610 290,552 215,480 200,465|455,450 470,430 545,368 625,312 640,314 652,335 663,450 663,560 656,612 645,618 625,610 545,552 470,480 455,465",
    "HalfMoneyBtn": "105,240 125,235 215,262 213,170 232,160 335,235 333,70 348,52 362,60 455,230 555,122 572,122 575,140 545,215 570,215 660,250 660,235 690,215 702,228 690,250 745,285 810,345 840,420 848,500 835,570 800,615 712,692 660,697 600,682 535,650 535,715 520,725 500,712 465,660 420,690 330,730 255,752 180,700 90,615 58,550 58,500 80,430 140,350 195,315 155,280 108,255|300,790 285,815 278,800 285,745 335,735",
    "DoubleHpMoabsBtn": "312,215 320,155 355,110 410,72 480,58 550,72 560,45 590,40 620,65 645,120 690,155 715,170 725,140 755,135 778,150 772,185 790,200 788,225 755,240 730,250 760,280 770,315 750,328 725,318 705,290 695,330 700,390 680,395 645,365 600,368 540,382 480,385 420,365 370,320 340,290 318,255|95,600 105,540 135,480 190,430 260,395 355,378 350,340 365,312 395,310 440,345 490,392 560,420 605,440 610,400 630,372 665,372 685,400 680,440 712,440 722,465 690,500 655,525 700,560 730,600 722,630 695,642 665,635 645,615 640,650 625,655 670,730 675,765 655,780 600,770 560,750 500,805 420,845 340,855 260,840 180,795 130,730 100,660",
    "ClicksBtn": "140,170 150,145 260,75 385,10 420,12 440,50 460,55 485,50 512,65 525,100 550,250 575,240 592,255 520,330 420,430 300,555 250,612 220,570 250,550 215,540 150,475 145,420 165,335 140,185"
        "|308,668 420,560 520,455 650,312 690,345 695,295 715,282 745,285 755,330 745,365 780,385 795,400 775,420 790,450 770,490 795,515 780,545 740,570 690,600 610,615 615,650 570,700 520,748 470,740 390,710 350,690"
        "|805,460 800,522 784,582 757,638 722,689 678,733 628,769 571,795 512,812 450,817 388,812 329,795 273,769 222,733 178,689 143,638 116,582 100,522 95,460 100,398 116,338 143,282 178,231 222,187 272,151 329,125 388,108 450,103 512,108 571,125 628,151 678,187 722,231 757,281 784,338 800,398",
    "ImpoppableBtn": "88,430 95,350 130,270 190,200 270,135 360,105 450,97 540,105 630,135 710,200 775,270 808,345 820,430 815,510 790,570 790,590 770,700 740,720 675,718 640,750 560,778 450,785 340,778 260,750 232,718 175,722 145,700 120,590 100,520",
    "OptionsBtn": "90,400 125,370 205,345 150,300 148,270 225,185 300,148 345,155 355,130 435,95 548,90 578,120 582,190 655,148 685,155 775,235 775,278 720,315 735,352 795,345 825,375 835,495 800,530 722,548 772,595 770,625 695,715 625,748 580,740 565,720 560,758 480,800 375,805 335,772 345,710 258,745 230,740 145,665 145,615 205,575 190,545 110,550 92,525",
    "HomeMonkeysBtn": "30,520 40,512 75,525 48,490 75,460 180,520 240,535 205,500 195,470 140,440 137,405 165,355 215,352 228,335 225,300 240,262 300,192 400,172 480,182 550,200 565,165 605,145 610,165 697,121 705,130 650,215 690,228 692,242 660,270 708,292 705,305 660,315 658,360 682,410 665,490 690,500 700,490 695,420 725,380 775,352 825,355 882,432 870,445 800,428 765,432 748,455 750,520 815,507 835,515 870,598 858,605 790,585 700,615 655,608 600,640 560,645 520,622 450,630 480,672 545,665 620,690 632,718 560,760 500,750 430,740 430,770 355,770 250,740 285,690 320,650 250,655 150,645 35,612 28,585 65,572 25,555",
    "BTD6Rogue-PlayRogueImage": "150,115 165,100 200,97 215,85 240,82 270,105 290,30 320,15 345,22 370,60 390,170 440,230 460,240 480,232 530,205 600,196 660,200 700,212 750,235 815,285 845,345 852,420 838,500 800,580 740,645 660,690 558,718 548,750 530,778 495,782 455,760 428,720 428,680 440,668 420,665 380,700 300,722 230,715 160,685 95,600 65,520 70,465 100,400 150,330 215,295 280,292 290,270 230,265 185,272 155,245 152,215 170,180 185,165 150,135",
    "PowersInShop-Powers-Button": "20,370 45,350 25,300 120,295 150,250 185,245 150,185 170,165 210,185 200,120 225,100 255,120 265,80 295,75 300,45 335,38 350,70 355,42 390,40 400,65 410,35 445,35 455,60 460,40 495,42 500,80 525,68 560,115 590,115 605,145 660,142 680,170 690,195 750,180 765,210 775,185 790,185 785,215 765,245 780,265 760,290 775,305 720,330 735,385 760,410 828,405 832,300 838,218 852,218 860,410 850,440 790,450 735,445 690,440 660,480 615,492 585,520 600,548 660,530 700,545 725,560 725,590 710,630 685,660 660,655 600,628 525,612 505,650 510,705 565,745 540,760 450,765 395,760 385,715 350,700 300,665 270,655 250,668 238,650 270,620 275,590 325,565 290,540 240,515 225,450 250,425 230,420 200,435 140,430 130,415 45,440 35,425 60,405 25,388"
        "|608,350 690,198 700,200 645,330 665,385 700,395 778,182 790,187 735,385 720,450 660,460 640,400 600,380|686,440 722,445 700,548 668,540|636,598 668,602 642,728 606,728",
    "BossChallenge": "85,300 110,245 150,190 200,160 260,145 290,125 320,115 385,62 395,70 385,115 430,105 480,130 485,150 470,185 500,175 550,108 565,112 570,150 625,108 640,115 635,150 660,130 725,102 735,112 715,145 705,165 745,175 750,215 735,235 790,235 797,250 780,275 735,285 735,300 810,315 815,335 800,350 830,390 828,470 838,515 875,532 872,545 840,550 800,550 795,640 770,650 765,690 740,680 710,695 685,685 680,710 650,700 645,740 620,725 600,750 580,752 565,730 560,745 625,775 615,788 565,790 520,830 440,855 390,855 320,830 275,795 268,750 275,700 300,660 300,650 260,660 180,668 120,650 70,640 52,625 50,575 70,520 75,440 110,425 105,395 85,350"
        "|100,300 250,200 450,150 700,200 750,450 600,600 450,750 300,600 150,500",
    "SandboxBtn": "135,275 450,218 488,195 440,135 430,110 440,62 455,46 680,100 690,120 678,180 655,192 590,222 585,235 775,590 728,745 285,850 268,835 165,535 150,530 125,285",
    "VortexEventIcon": "38,690 35,640 75,500 80,405 100,392 135,398 160,380 235,305 250,300 395,150 412,142 428,152 430,190 420,235 470,200 540,146 560,150 563,185 550,225 600,185 640,155 715,143 730,160 715,200 690,235 700,265 745,285 758,300 750,330 740,340 790,385 825,390 832,405 800,425 795,460 770,480 735,470 712,490 710,500 850,535 862,555 855,575 800,600 610,648 540,700 450,740 330,758 200,742 120,725 65,710",
    "ContestedTerritoryEventBtn": "145,415 155,385 205,330 215,250 245,185 300,130 370,100 450,90 540,92 620,115 690,170 730,230 750,300 752,412 780,470 795,515 790,570 750,625 690,670 620,700 540,710 535,740 545,775 450,790 360,780 325,750 243,700 300,655 270,630 250,605 190,590 165,500 170,480 143,430",
    "BloonsTD6 Mod Helper-ModsBtn": "135,360 155,290 200,240 260,220 520,150 570,148 640,165 690,210 712,260 715,285 640,330 640,350 500,490 398,515 340,640 300,690 250,705 200,695 180,660 150,500 135,400"
        "|430,555 640,335 660,315 690,285 700,270 780,215 795,218 892,315 895,335 845,385 843,405 815,440 790,450 720,520 560,683 545,690 425,700 405,692 405,670"
        "|690,520 775,470 790,495 793,530 778,560 740,575 700,570 680,550",
}

# disc colour left along an outline: (lowest hue, highest hue, lowest value)
# windows in the art where the button's disc shows through
HOLES = {"OptionsBtn": "396,405 450,405 488,440 488,490 449,519 396,470"}
TRIM = {"OptionsBtn": (170, 200, 0.55), "DoubleHpMoabsBtn": (170, 198, 0.55), "ApopalypseBtn": (170, 200, 0.45), "HomeMonkeysBtn": (170, 215, 0.35), "SandboxBtn": (170, 215, 0.35), "MilitaryBtn": (60, 150, 0.65), "BloonsTD6 Mod Helper-ModsBtn": (160, 215, 0.5), "MagicBtn": (225, 280, 0.6)}

def hand(name, size, table=None):
    mask = Image.new("L", size, 0)
    for shape in (table or HAND)[name].split("|"):
        ImageDraw.Draw(mask).polygon([(float(x) * size[0] / 900, float(y) * size[1] / 900) for x, y in (p.split(",") for p in shape.split())], fill=255)
    return np.array(mask) > 127

# plain round buttons with nothing on them: all medallion, no dump needed
EMPTY = {"WoodenRoundButton": (512, 512)}

def load(name):
    return np.array(Image.open(f"{dump}/{name}-before.png").convert("RGBA")).astype(np.int16)

def hsv(a):
    h = np.array(Image.fromarray(a[..., :3].astype(np.uint8), "RGB").convert("HSV")).astype(np.float32)
    return h[..., 0] * 360 / 255, h[..., 1] / 255, h[..., 2] / 255

def flood(seed, allowed):
    grown = seed & allowed
    while True:
        n = grown.copy()
        n[1:] |= grown[:-1]; n[:-1] |= grown[1:]; n[:, 1:] |= grown[:, :-1]; n[:, :-1] |= grown[:, 1:]
        n &= allowed
        if n.sum() == grown.sum(): return n
        grown = n

def morph(mask, f):
    return np.array(Image.fromarray((mask * 255).astype(np.uint8)).filter(f)) > 127

# the shape of a button and of its disc, read from the one icon whose disc is bare
play = load("BlueRoundPlayBtn")
h, s, v = hsv(play)
outline = play[..., 3] > 128
blue = outline & (h > 170) & (h < 215) & (s > 0.55)
centre = np.zeros_like(outline); centre[200:312, 110:150] = True
disc = flood(centre, blue)
outside = np.zeros_like(outline); outside[0] = outside[-1] = outside[:, 0] = outside[:, -1] = True
disc = ~flood(outside, ~disc)

def scaled(mask, size):
    return np.array(Image.fromarray((mask * 255).astype(np.uint8)).resize(size, Image.BILINEAR)) > 127

def rim_shape(size):
    return ring300[..., 3] > 128 if size == (300, 300) else scaled(outline, size)

def depth(mask):
    d = np.zeros(mask.shape); left = mask.copy()
    while left.any():
        d += left
        left = morph(left, ImageFilter.MinFilter(3))
    return d

def medallion(size):
    w, h = size
    shape, hole = rim_shape(size), scaled(disc, size)
    k = w / 512
    yy, xx = np.mgrid[0:h, 0:w]
    ys, xs = np.nonzero(hole)
    cx, cy = (xs.min() + xs.max()) / 2, (ys.min() + ys.max()) / 2
    angle = np.arctan2(yy - cy, xx - cx)
    radius = np.hypot(xx - cx, yy - cy) / ((xs.max() - xs.min()) / 2)
    img = np.zeros((h, w, 4), np.float32)

    def paint(where, colour):
        img[where] = (*colour, 255)

    # gold rim: a bevel lit from above, grooves, a ring of beads and four studs
    band = shape & ~hole
    light = np.clip(1 - (yy - cy) / (h * 0.45), 0, 2) / 2
    ramp = np.array([(94, 68, 8), (138, 106, 18), (184, 144, 31), (239, 211, 106), (255, 241, 180)], np.float32)
    t = light * (len(ramp) - 1)
    i = np.minimum(t.astype(int), len(ramp) - 2)
    gold = ramp[i] + (ramp[i + 1] - ramp[i]) * (t - i)[..., None]
    img[band, :3] = gold[band]; img[band, 3] = 255
    d = depth(band)
    width = np.median(depth(band)[band]) * 2
    across = d / max(width, 1)
    paint(band & (d <= 7 * k), (58, 40, 6))
    paint(band & (d > 7 * k) & (d <= 11 * k), (255, 236, 160))
    middle = band & (d > 16 * k) & ~morph(hole, ImageFilter.MaxFilter(int(16 * k) | 1))
    paint(middle & (np.cos(angle * 60) > 0.45), (84, 60, 8))
    paint(middle & (np.cos(angle * 60) > 0.9), (255, 244, 196))
    lip = band & morph(hole, ImageFilter.MaxFilter(int(14 * k) | 1))
    paint(lip, (239, 211, 106))
    paint(band & morph(hole, ImageFilter.MaxFilter(int(6 * k) | 1)), (58, 40, 6))

    # black inside, faint gold rays, a fine gold line and dots
    fade = np.clip(radius, 0, 1)[..., None]
    black = np.array((28, 32, 41), np.float32) * (1 - fade) + np.array((7, 8, 11), np.float32) * fade
    img[hole, :3] = black[hole]; img[hole, 3] = 255
    rays = hole & (np.sin(angle * 20) > 0.45) & (radius > 0.25) & (radius < 0.84)
    img[rays, :3] += np.array((26, 20, 4), np.float32)
    paint(hole & (radius > 0.86) & (radius < 0.885), (150, 116, 26))
    paint(hole & (radius > 0.915) & (radius < 0.945) & (np.cos(angle * 40) > 0.8), (138, 106, 18))

    mid = morph(band, ImageFilter.MinFilter(int(width * 0.5) | 1))
    for a in (-math.pi / 2, 0, math.pi / 2, math.pi):
        ray = mid & (np.abs(np.angle(np.exp(1j * (angle - a)))) < 0.02)
        if not ray.any(): continue
        px, py = xx[ray].mean(), yy[ray].mean()
        diamond = np.abs(xx - px) + np.abs(yy - py)
        paint(shape & (diamond <= 17 * k), (58, 40, 6))
        paint(shape & (diamond <= 13 * k), (255, 241, 180))
        paint(shape & (diamond <= 13 * k) & (xx - px + yy - py > 0), (214, 178, 60))
    img[..., 3] = np.where(shape, 255, 0)
    return np.clip(img, 0, 255).astype(np.uint8)

group300 = ["AchievementsBtn", "OptionsBtn", "StoreBtn", "VortexEventIcon", "OdysseyEventBtn"]
ring300 = np.median(np.stack([load(n) for n in group300]), axis=0).astype(np.int16)

# discs shaded so pale in places that the usual saturation misses them
PALE = {"PrimaryBtn": 0.15}

# the same 16 average colours Core/Medallions.cs takes of the middle of a picture (rows bottom up)
def prints(rgb):
    h, w = rgb.shape[:2]
    out = []
    for cell in range(16):
        x0, y0 = w // 4 + cell % 4 * w // 8, h // 4 + cell // 4 * h // 8
        x1 = max(x0 + 1, w // 4 + (cell % 4 + 1) * w // 8)
        y1 = max(y0 + 1, h // 4 + (cell // 4 + 1) * h // 8)
        out += [int(rgb[y0:y1, x0:x1, c].sum()) // ((x1 - x0) * (y1 - y0)) for c in range(3)]
    return bytes(out)

# a name the game uses for two pictures gets a second file
def place(name, mark):
    path = f"{out}/{name}.mask"
    if not os.path.exists(path):
        return path
    with open(path, "rb") as f:
        data = f.read()
    w, h = struct.unpack("<HH", data[:4])
    old = zlib.decompress(data[4:], -15)[w * h:]
    if old and sum(abs(a - b) for a, b in zip(old, mark)) > 12 * len(mark):
        return f"{out}/{name}.2.mask"
    return path

# The rim is one picture shared by every button: the value most of them have at a pixel.
BIG = ["HomePlayBtn", "HomeMonkeysBtn", "HomeMonkeyKnowledgeBtn", "HomeInstaPowersBtn", "CoOpIcon", "LegendsBtn", "BloonsTD6 Mod Helper-ModsBtn",
       "MapBeginnerBtn", "MapIntermediateBtn", "MapAdvancedBtn", "MapExpertBtn", "ModeSelectEasyBtn", "ModeSelectMediumBtn",
       "ModeSelectHardBtn", "DeflationBtn", "SandboxBtn", "AlternateBloonsBtn", "BlueRoundPlayBtn", "PatchNotesMonkeyIcon", "PrimaryBtn", "BossChallenge"]
SMALL = ["AchievementsBtn", "OptionsBtn", "StoreBtn", "TrophyStoreBtn", "VortexEventIcon", "OdysseyEventBtn", "CollectingEventChristmasBtn",
         "CollectingEventFireworksBtn", "EventRaceBtn", "ContestedTerritoryEventBtn"]
blanks = {}

# The blank button laid over a size's rim: small buttons are not an exact shrink of the big one.
def fitted(rim, size):
    source = Image.fromarray(play.astype(np.uint8))
    def laid(box):
        return np.array(source.resize(size, Image.LANCZOS, box=box)).astype(np.float32)
    band = (rim[..., 3] > 200) & ~morph(scaled(disc, size), ImageFilter.MaxFilter(3))
    def cost(box):
        return np.minimum(np.abs(laid(box) - rim)[..., :3].max(axis=2)[band], 60).mean()
    box = [0.0, 0.0, 512.0, 512.0]
    best = cost(box)
    for step in (16, 8, 4, 2, 1, 0.5):
        moved = True
        while moved:
            moved = False
            for i in range(4):
                for change in (step, -step):
                    trial = list(box)
                    trial[i] += change
                    if trial[0] < 0 or trial[1] < 0 or trial[2] > 512 or trial[3] > 512: continue
                    c = cost(trial)
                    if c < best - 1e-3: box, best, moved = trial, c, True
    print(size, "blank at", box, round(float(best), 1))
    return laid(box)

# (rim picture, the blank button's own picture, where only the second may be used)
def blank(size):
    if size not in blanks:
        stack = np.stack([load(n) for n in (SMALL if size == (300, 300) else BIG)]).astype(np.float32)
        middle = np.median(stack, axis=0)
        near = np.abs(stack - middle).max(axis=3) < 14
        count = near.sum(axis=0)
        rim = (stack * near[..., None]).sum(axis=0) / np.maximum(count, 1)[..., None]
        rim[count == 0] = middle[count == 0]
        bare = fitted(rim, size)
        yy, xx = np.mgrid[0:size[1], 0:size[0]]
        white = (bare[..., :3] > 200).all(axis=2) & (np.hypot(xx - size[0] / 2, yy - size[1] / 2) < size[0] * 0.28)
        white = morph(white, ImageFilter.MaxFilter(9))
        bare[white] = bare[:, ::-1][white]
        deep = morph(scaled(disc, size), ImageFilter.MinFilter(int(size[0] * 0.06) | 1))
        blanks[size] = (rim, bare, deep)
    return blanks[size]

# what differs from the blank button is art; a darker copy of the blank is the art's shadow
def differs(a, size):
    rim, bare, deep = blank(size)
    a = a.astype(np.float32)
    same = np.zeros(deep.shape, bool)
    for picture, where in ((rim, ~deep), (bare, np.ones_like(deep))):
        gap = np.abs(a - picture)[..., :3].max(axis=2)
        k = (a[..., :3] * picture[..., :3]).sum(axis=2) / np.maximum((picture[..., :3] ** 2).sum(axis=2), 1)
        shadow = (np.abs(a[..., :3] - picture[..., :3] * k[..., None]).max(axis=2) < 14) & (k > 0.55) & (k < 1.02)
        same |= where & (picture[..., 3] > 40) & ((gap <= 26) | shadow)
    # nothing behind the art is plain white
    return (a[..., 3] > 60) & (~same | (a[..., :3].min(axis=2) > 225))

def sprite(name, second=False):
    a = load(name)
    size = (a.shape[1], a.shape[0])
    opaque = a[..., 3] > 40
    # the bare play button is its white triangle and nothing else
    if name.startswith("BlueRoundPlayBtn"):
        return opaque & (a[..., :3].min(axis=2) > 200)
    plain = name.replace("(Clone)", "") + (".2" if second else "")
    if plain in HAND:
        keep = opaque & hand(plain, size)
        if plain in HOLES:
            keep &= ~hand(plain, size, HOLES)
        if plain in TRIM:
            lo, hi, least = TRIM[plain]
            h, s, v = hsv(a)
            edge = keep & ~morph(keep, ImageFilter.MinFilter(11))
            keep &= ~(edge & (h >= lo) & (h <= hi) & (s > 0.35) & (v > least))
        return keep
    shape, hole = rim_shape(size), scaled(disc, size)
    ref = ring300 if size == (300, 300) else np.array(Image.fromarray(play.astype(np.uint8)).resize(size)).astype(np.int16)
    h, s, v = hsv(a)
    ring_bg = ~hole & (ref[..., 3] > 0) & (np.abs(a[..., :3] - ref[..., :3]).max(axis=2) <= (70 if size == (300, 300) else 48))
    if name == "ContestedTerritoryEventBtn":
        ring_bg = shape & ~hole & (h > 185) & (h < 235)
    hues = DISCS.get(name.replace("(Clone)", ""), [(170, 215)])
    match = np.zeros_like(opaque)
    for lo, hi in hues:
        match |= (h >= lo) & (h <= hi) & (s > PALE.get(name.replace("(Clone)", ""), 0.45)) & (v > 0.35)
    near = morph(hole, ImageFilter.MaxFilter(9))
    edge = near & ~morph(hole, ImageFilter.MinFilter(9))
    disc_bg = flood(edge & match, match & near) | (match & edge)
    plain = name.replace("(Clone)", "")
    rules = ~ring_bg & ~disc_bg if plain in DISCS else differs(a, size)
    keep = opaque & (rules | pinned(name, size) | kept(name, size))
    # thin slivers left along edges are not sprite
    keep = keep & morph(morph(keep, ImageFilter.MinFilter(5)), ImageFilter.MaxFilter(7))
    # nor are specks
    left = keep.copy()
    while left.any():
        y, x = np.argwhere(left)[0]
        seed = np.zeros_like(left); seed[y, x] = True
        area = flood(seed, left)
        if area.sum() < opaque.size * 0.004: keep &= ~area
        left &= ~area
    # pinholes inside the sprite are part of it
    gaps = opaque & ~keep
    while gaps.any():
        y, x = np.argwhere(gaps)[0]
        seed = np.zeros_like(gaps); seed[y, x] = True
        area = flood(seed, gaps)
        if area.sum() < opaque.size * 0.012: keep |= area
        gaps &= ~area
    return keep

# files are stored bottom row first, the order the game hands pixels over in
def write(path, w, h, data):
    with open(path, "wb") as f:
        packer = zlib.compressobj(9, zlib.DEFLATED, -15)
        f.write(struct.pack("<HH", w, h) + packer.compress(data) + packer.flush())

import re
source = open(os.path.join(root, "Core", "Recolour.cs"), encoding="utf-8").read()
rings = set(re.findall(r'"([^"]+)"', source[source.index("Rings"):source.index("};", source.index("Rings"))]))
sizes = set()
for file in sorted(os.listdir(dump)):
    name = file[:-len("-before.png")]
    if not file.endswith("-before.png") or name.replace("(Clone)", "") in NONE or sys.argv[1:] and name not in sys.argv[1:]:
        continue
    plain = name.replace("(Clone)", "")
    if not (plain in rings or name.startswith("HeroIcon") or ("Event" in name and name.endswith(("Btn", "Icon")))
            or (name.startswith("Home") and name.endswith("Btn") and name != "HomeBtn")):
        continue
    # the game reuses some names for tall hero cards, which have no disc to replace
    picture = Image.open(f"{dump}/{file}")
    if picture.height > picture.width * 1.1:
        continue
    mark = prints(np.flipud(load(name)))
    path = place(name, mark)
    mask = sprite(name, path.endswith(".2.mask"))
    h, w = mask.shape
    sizes.add((w, h))
    write(path, w, h, np.flipud(mask).astype(np.uint8).tobytes() + mark)
    print(name)
for w, h in [] if sys.argv[1:] else sizes:
    write(f"{out}/medallion-{w}x{h}.rgba", w, h, np.flipud(medallion((w, h))).tobytes())

for name, (w, h) in {}.items() if sys.argv[1:] else EMPTY.items():
    with open(os.path.join(out, name + ".mask"), "wb") as f:
        deflate = zlib.compressobj(9, zlib.DEFLATED, -15)
        f.write(struct.pack("<HH", w, h) + deflate.compress(bytes(w * h)) + deflate.flush())
