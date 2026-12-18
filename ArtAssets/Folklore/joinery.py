"""Secondary carpentry, theatre upholstery and service fittings for floor bays."""
def fittings(i,panel,api):
    globals().update({k:v for k,v in api.items() if not k.startswith('_')})
    if not panel:
        if i==0:
            for z in [.228,.609,1.392,1.91]:
                ring(-1.32,-.069,z,.148,brass,.009)
                ring(-1.32,-.069,z,.119,timber,.012)
                for j in range(8):
                    a=j*pi/4
                    disc(-1.32+.134*cos(a),-.078,z+.134*sin(a),.013,gold)
            for j in range(18):
                box((j-8.5)*.18,-.089,2.631,.113,.058,.058,brass)
        if i==1:
            for z in [.128,1.132,2.22]:
                box(1.626,-.092,z,.111,.029,.114,ash)
                line((1.664,-.113,z-.08),(1.664,-.113,z+.08),.019,grey)
                for dz in [-.032,.032]:disc(1.604,-.117,z+dz,.009,brass)
                box(-1.594,-.068,z,.122,.386,.049,grey)
            for j in range(7):
                for s in [-1,1]:
                    x=1.371+(j-3)*.05
                    line((x,-.124,1.451),(x+s*.057,-.124,1.901),.002,ash)
            for j in range(16):
                box(-.267+j*.095,-.477,2.463,.009,.218,.022,iron)
        if i==2:
            for s in [-1,1]:
                for z in [.047,.29]:
                    box(s*1.36,0,z,.57,.26,.048,brass)
                for j in range(5):
                    a=.191+.15*j
                    x=s*1.47*cos(a);z=1.108+1.47*sin(a)
                    disc(x,-.055,z,.041,brass)
                    disc(x,-.069,z,.022,gold)
                for j in range(3):
                    box(1.518*s,-.014,2.113+j*.177,.223,.078,.021,timber)
        if i==3:
            for z in [.336,.48,1.701,1.813]:
                for j in range(3):
                    x=-1.538+j*.086;y=.12-j*.225;r=.129 if j==0 else .078
                    line((x,y,z),(x,y,z+.037),r,brass)
                    for k in range(6):
                        a=k*pi/3
                        line((x+r*.86*cos(a),y+r*.86*sin(a),z-.009),(x+r*.86*cos(a),y+r*.86*sin(a),z+.049),.008,iron)
            for x in [.993,1.551]:
                box(x,0,.079,.036,2.98,.022,brass)
        if i==4:
            for j in range(7):
                x=1.155+.078*j
                ball(x,-.254,2.207,.038,.049,.063,bone if j%2 else wine)
            for z in [.166,.697]:
                box(1.39,-.131,z,.492,.03,.038,brass)
            for j in range(17):
                x=-1.546+j*.021
                tube([(x,-.187,1.16),(x,-.243,1.066),(-1.403+j*.005,-.214,.915)],[.006,.007,.002],gold,6)
            for j in range(11):
                z=.871+j*.048
                box(1.23,-.087,z,.073,.032,.009,brass)
        if i==5:
            for s in [-1,1]:
                for z in [.49,1.766,2.516]:
                    box(1.553*s,0,z,.217,.225,.103,iron)
                    for d in [-1,1]:disc(1.553*s+d*.06,-.118,z,.017,brass)
                for j in range(7):
                    x=s*(1.476+j*.026)
                    tube([(x,-.093,.55),(x+.016,-.095,1.22),(x-.008,-.094,1.736)],[.001,.004,.002],'35251f',5)
            for j in range(7):
                a=tau*j/7
                line((-.983+.121*cos(a),-.162+.121*sin(a),2.026),(-.983+.071*cos(a),-.162+.071*sin(a),1.921),.005,iron)
            hoop(-.983,-.162,1.921,.071,.071,.005,iron)
        if i==6:
            for s in [-1,1]:
                for k in range(11):
                    x=s*(1.09+k*.044)
                    tube([(x,-.175,.017),(s*(1.433+.012*k),-.079,1.194),(x+.083*s,-.142,2.623)],[.054,.025,.067],lacquer if k%3 else silk)
                for j in range(15):
                    x=s*(.15+.083*j)
                    z=2.665-.276*abs(sin(x*pi/1.46))
                    line((x,-.112,z),(x,-.124,z-.079),.004,gold)
                    ball(x,-.124,z-.079,.009,.009,.015,gold,8)
    elif i==0:
        for j in range(6):
            for k in range(5):
                x=(j-2.5)*.27;z=.215+k*.272
                ring(x,-.369,z-.079,.035,brass,.006)
                for d in [-1,1]:box(x,-.341,z+.046+d*.024,.112,.008,.008,brass)
        for x in [-.521,-.296,.467]:
            line((x,-.103,1.74),(x,-.103,1.767),.071,timber)
            ball(x,-.103,1.773,.021,.021,.017,brass,8)
    elif i==1:
        for s in [-1,1]:
            box(1.246*s,-.091,1.607,.068,.089,1.152,ash)
        for j in range(22):
            ball(.995,-.143,1.956-j*.046,.007,.007,.012,grey,8)
        line((.995,-.143,1.96),(.995,-.143,.934),.003,iron)
        ball(.995,-.143,.914,.023,.023,.052,brass)
    elif i==2:
        for x in [-.664,0,.664]:
            for j in range(3):
                z=.784+j*.411
                for r in [.146,.124]:ring(x,-.089,z,r,timber,.009)
                for s in [-1,1]:
                    line((x+s*.296,-.082,z),(x,-.082,z+.198),.014,timber)
                    line((x+s*.296,-.082,z),(x,-.082,z-.198),.014,timber)
    elif i==3:
        for x in [-.274,.274]:
            for j in range(29):
                a=-.76+4.69*j/28
                r=.122 if j%4==0 else .144
                line((x+r*cos(a),-.202,1.766+r*sin(a)),(x+.166*cos(a),-.202,1.766+.166*sin(a)),.004,red if j<5 else black)
            disc(x,-.212,1.766,.028,iron)
            ring(x,-.208,1.766,.198,grey,.008)
            for j in range(5):disc(x,-.188,.612+j*.165,.011,brass)
    elif i==4:
        for x in [-.701,0,.701]:
            for k in range(5):
                u=x+(k-2)*.112
                ball(u,-.077,1.197,.076,.061,.269,'753342')
                for j in range(3):disc(u,-.137,1.025+.139*j,.012,brass)
            for s in [-1,1]:
                line((x+s*.318,-.349,.924),(x+s*.318,-.026,.924),.026,timber)
            box(x,-.357,.859,.604,.014,.011,brass)
    elif i==5:
        for j in range(4):
            for k in range(5-j):
                x=.116+j*.085+k*.176;z=.101+j*.152
                for r in [.028,.053]:ring(x,-.477,z,r,timber,.002)
        for j in range(6):
            z=.96+j*.31
            line((-.42,-.146,z),(-.42,-.146,z+.038),.134,grey)
        for z in [.151,.826]:box(-.42,-.392,z,.884,.067,.047,grey)
        for x in [-.761,-.084]:disc(x,-.447,.677,.023,brass)
    elif i==6:
        for s in [-1,1]:
            for j in range(9):
                x=s*(.056+j*.074)
                tube([(x,-.423,.861),(x,-.448,.738),(x,-.424,.319)],[.034,.022,.032],silk if j%2 else lacquer,8)
                line((x,-.436,.316),(x,-.438,.221),.004,gold)
                ball(x,-.438,.217,.008,.008,.011,gold,8)
            for z in [1.135,1.168]:hoop(.596*s,-.21,z,.081,.081,.011,gold)
            for z,r in [(1.058,.082),(.98,.064),(.965,.105)]:hoop(.322*s,-.261,z,r,r,.005,brass)
            line((.322*s,-.261,1.066),(.322*s,-.261,1.068),.073,timber)
        hoop(0,-.171,1.172,.104,.084,.009,brass)
        ball(0,-.171,1.23,.028,.028,.022,brass)

