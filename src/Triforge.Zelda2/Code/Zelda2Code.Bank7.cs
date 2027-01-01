// Made by tools/zelda2/translate.py from z2disassembly (CC0, https://github.com/FiendsOfTheElements/z2disassembly).
namespace Triforge.Zelda2;

public sealed partial class Zelda2Code
{
    private void LBank6Code0_7C032()
    {
        A = 0x06;
        _n = _z = A;
        From(0xC036); SwapPRG_7FFCC(); if (_to != 0xC036) return;
        From(0xC039); Go(0x8000); if (_to != 0xC039) return;
        At_7C388();
        return;
    }

    private void TheFrame()
    {
        goto LC07B;
    LC060:
        Push(A);
        A = X;
        Push(A);
        A = Y;
        Push(A);
        A = 0x06;
        _n = _z = A;
        From(0xC069); SwapPRG_7FFCC(); if (_to != 0xC069) return;
        From(0xC06C); Go(0x9000); if (_to != 0xC06C) return;
        From(0xC06F); SwapToSavedPRG_7FFC9(); if (_to != 0xC06F) return;
        A = Pull();
        Y = A;
        A = Pull();
        X = A;
        A = Pull();
        Flags = Pull();
        BackFromFrame();
        return;
    LC077:
        Flags = Pull();
        Go(0xA610);
        return;
    LC07B:
        Push(Flags);
        _n = R[0x100];
        V = (R[0x100] & 0x40) != 0;
        if (_n < 0x80) goto LC060;
        if (!V) goto LC077;
        Flags = Pull();
        Push(A);
        A = R[0xFF];
        A &= 0x7C;
        A |= R[0x747];
        R[0xFF] = A;
        Write(0x2000, A);
        A = R[0x727];
        if (A == 0) goto LC096;
    LC096:
        Y = 0x00;
        A = R[0xFE];
        A &= 0xE0;
        Y = R[0x726];
        if (Y != 0) goto LC0A8;
        A = R[0xFE];
        A |= 0x18;
        A |= R[0x768];
    LC0A8:
        R[0xFE] = A;
        A &= 0xE1;
        Write(0x2001, A);
        X = Read(0x2002);
        A = 0x00;
        Write(0x2005, A);
        Write(0x2005, A);
        Write(0x2003, A);
        A = 0x02;
        Write(0x4014, A);
        A = R[0x7AE];
        _n = _z = A;
        if (A == 0) goto LC0CA;
        From(0xC0C9); At_7FD82(); if (_to != 0xC0C9) return;
    LC0CA:
        A = R[0x725];
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        X = A;
        A = Read(0xC03D + X);
        R[0x00] = A;
        A = Read(0xC03E + X);
        _n = _z = A;
        R[0x01] = A;
        From(0xC0DB); At_7D2EC(); if (_to != 0xC0DB) return;
        A = 0x3F;
        Write(0x2006, A);
        Y = 0x00;
        Write(0x2006, Y);
        Write(0x2006, Y);
        Write(0x2006, Y);
        A = R[0x768];
        if (A != 0) goto LC103;
        A = R[0xFF];
        Write(0x2000, A);
        X = Read(0x2002);
        A = R[0xFD];
        Write(0x2005, A);
        A = R[0xFC];
        Write(0x2005, A);
    LC103:
        A = R[0xFE];
        Write(0x2001, A);
        X = R[0x725];
        if (X == 0) goto LC11C;
        Y++;
        C = X >= 0x01;
        if (X == 0x01) goto LC119;
        Y++;
        A = 0x00;
        C = X >= 0x02;
        _n = _z = (byte)(X - 0x02);
        if (X != 0x02) goto LC12C;
    LC119:
        R[0x725]--;
    LC11C:
        X = Read(0xC05D + Y);
        A = 0x00;
        R[0x301 + X] = A;
        A = 0xFF;
        R[0x302 + X] = A;
        A = R[0x725];
        _n = _z = A;
    LC12C:
        R[0x725] = A;
        From(0xC131); RelatedToSound_7C1C1(); if (_to != 0xC131) return;
        A = R[0xF7];
        _n = _z = A;
        R[0x744] = A;
        From(0xC139); ControllersInput_7D346(); if (_to != 0xC139) return;
        A = R[0xDE];
        if (A == 0) goto LC146;
        A = R[0x763];
        A |= R[0x764];
        if (A != 0) goto LC14E;
    LC146:
        A = R[0x729];
        _n = _z = A;
        if (A == 0) goto LC14E;
        From(0xC14D); RelatedToPausePaneRoutine_7C1CD(); if (_to != 0xC14D) return;
    LC14E:
        A = R[0x74C];
        if (A == 0) goto LC164;
        C = A >= 0x02;
        if (A < 0x02) goto LC1A8;
        A = R[0x524];
        if (A < 0x03) goto LC169;
        C = A >= 0x07;
        if (A >= 0x07) goto LC169;
        if (A < 0x07) goto LC1A8;
    LC164:
        A = R[0x524];
        if (A != 0) goto LC1A8;
    LC169:
        X = 0x0C;
        R[0x500]--;
        if (R[0x500] < 0x80) goto LC177;
        A = 0x14;
        R[0x500] = A;
        X = 0x18;
    LC177:
        A = R[0x501 + X];
        if (A == 0) goto LC17F;
        R[0x501 + X]--;
    LC17F:
        X--;
        if (X < 0x80) goto LC177;
        R[0x012]++;
        X = 0x00;
        Y = 0x09;
        A = R[0x51A];
        A &= 0x02;
        R[0x00] = A;
        A = R[0x51B];
        A &= 0x02;
        A ^= R[0x00];
        _z = A;
        C = false;
        if (_z == 0) goto LC19B;
        C = true;
    LC19B:
        _c = (R[0x51A + X] & 1) != 0;
        R[0x51A + X] = (byte)(R[0x51A + X] >> 1 | (C ? 0x80 : 0));
        C = _c;
        X++;
        Y--;
        _n = _z = Y;
        if (Y != 0) goto LC19B;
        From(0xC1A4); RemoveAllSpritesExceptSprite0_7D250(); if (_to != 0xC1A4) return;
        From(0xC1A7); At_7C2CA(); if (_to != 0xC1A7) return;
    LC1A8:
        A = Read(0x2002);
        A = R[0xFF];
        A |= 0x80;
        R[0xFF] = A;
        Write(0x2000, A);
        A = Pull();
        _n = _z = A;
        BackFromFrame();
        return;
    }

    private void At_7C1B6()
    {
        A = R[0x7AB];
        C = false;
        Add(0xD8);
        _n = _z = A;
        R[0x7AB] = A;
        if (!C) goto LC1CC;
        RelatedToSound_7C1C1(); return;
    LC1CC:
        Back();
        return;
    }

    private void RelatedToSound_7C1C1()
    {
        A = 0x06;
        _n = _z = A;
        From(0xC1C5); SwapPRG_7FFCC(); if (_to != 0xC1C5) return;
        From(0xC1C8); Go(0x9000); if (_to != 0xC1C8) return;
        SwapToPRG0_7FFC5();
        return;
    }

    private void RelatedToPausePaneRoutine_7C1CD()
    {
        From(0xC1CF); SwapToPRG0_7FFC5(); if (_to != 0xC1CF) return;
        A = R[0x736];
        C = A >= 0x0B;
        _n = _z = (byte)(A - 0x0B);
        if (A != 0x0B) { At_7C220(); return; }
        From(0xC1D9); At_7C1DD(); if (_to != 0xC1D9) return;
        SwapToSavedPRG_7FFC9();
        return;
    }

    private void At_7C1DD()
    {
        From(0xC1DF); FUNCTIONCONVERT706And707ToRx5plusW_7CF30(); if (_to != 0xC1DF) return;
        C = A >= 0x01;
        if (A != 0x01) goto LC206;
        A = R[0x56B];
        C = A >= 0x02;
        if (A != 0x02) goto LC206;
        A = R[0x561];
        C = A >= 0x06;
        if (A != 0x06) goto LC206;
        A = R[0x3B];
        C = A >= 0x02;
        if (A < 0x02) goto LC206;
        A = R[0x796];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        if (!C) goto LC206;
        A = 0x01;
        _n = _z = A;
        R[0x524] = A;
        Go(0xA7AB);
        return;
    LC206:
        A = R[0x524];
        if (A == 0) goto LC218;
        A = R[0x74C];
        C = A >= 0x02;
        _n = _z = (byte)(A - 0x02);
        if (A >= 0x02) goto LC218;
        From(0xC214); RemoveAllSpritesExceptSprite0_7D250(); if (_to != 0xC214) return;
        From(0xC217); Go(0x968D); if (_to != 0xC217) return;
    LC218:
        A = R[0x74C];
        _n = _z = A;
        if (A != 0) goto LC233;
        Go(0x9D91);
        return;
    LC233:
        C = A >= 0x02;
        _n = _z = (byte)(A - 0x02);
        if (A >= 0x02) goto LC245;
        Go(0x9D54);
        return;
    LC245:
        C = A >= 0x05;
        _n = _z = (byte)(A - 0x05);
        if (A >= 0x05) { At_7C220(); return; }
        From(0xC24B); SwapToSavedPRG_7FFC9(); if (_to != 0xC24B) return;
        Go(0xB082);
        return;
    }

    private void At_7C220()
    {
        A = R[0x524];
        Y = R[0x567];
        _n = _z = Y;
        if (Y != 0) goto LC23A;
        From(0xC22A);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    LC23A:
        From(0xC23C);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void At_7C24F()
    {
        From(0xC251); SwapToSavedPRG_7FFC9(); if (_to != 0xC251) return;
        From(0xC254); At_7C258(); if (_to != 0xC254) return;
        SwapToPRG0_7FFC5();
        return;
    }

    private void At_7C258()
    {
        A = Read(Word(0x0E) + Y);
        R[0x53E + X] = A;
        Y++;
        A = Read(Word(0x0E) + Y);
        R[0x54C + X] = A;
        X++;
        _n = _z = X;
        Back();
        return;
    }

    private void SetItemRAMBitTo0Bits03_7C295()
    {
        From(0xC297); At_7C2B3(); if (_to != 0xC297) return;
        if (!C) goto LC2A0;
        A &= Read(0xC285 + X);
        _n = _z = A;
        Write(Word(0x00) + Y, A);
        Back();
        return;
    LC2A0:
        A &= Read(0xC289 + X);
        _n = _z = A;
        Write(Word(0x00) + Y, A);
        Back();
        return;
    }

    private void At_7C2A6()
    {
        From(0xC2A8); At_7C2B3(); if (_to != 0xC2A8) return;
        if (!C) goto LC2AF;
        A &= Read(0xC28D + X);
        _n = _z = A;
        Back();
        return;
    LC2AF:
        A &= Read(0xC291 + X);
        _n = _z = A;
        Back();
        return;
    }

    private void At_7C2B3()
    {
        From(0xC2B5); FUNCTIONCONVERT706And707ToRx5plusW_7CF30(); if (_to != 0xC2B5) return;
        A = (byte)(A << 1);
        Y = A;
        A = Read(0xC265 + Y);
        R[0x00] = A;
        A = Read(0xC266 + Y);
        R[0x01] = A;
        A = R[0x561];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        Y = A;
        A = Read(Word(0x00) + Y);
        _n = _z = A;
        Back();
        return;
    }

    private void At_7C2CA()
    {
        Y = 0x00;
        _n = _z = Y;
        R[0x727] = Y;
        R[0x729] = Y;
        From(0xC2D4); At_7D174(); if (_to != 0xC2D4) return;
        From(0xC2D7);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void At_7C2E6()
    {
        From(0xC2E8); At_7D168(); if (_to != 0xC2E8) return;
        From(0xC2EB);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void At_7C31E()
    {
        From(0xC320); At_7D168(); if (_to != 0xC320) return;
        From(0xC323);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void At_7C33C()
    {
        A = 0x05;
        _n = _z = A;
        From(0xC340); SwapPRG_7FFCC(); if (_to != 0xC340) return;
        From(0xC343); SwapCHR_7FFB1(); if (_to != 0xC343) return;
        A = 0x80;
        R[0x100] = A;
        A = 0x00;
        _n = _z = A;
        R[0x76C] = A;
        Back();
        return;
    }

    private void At_7C34F()
    {
        From(0xC351); SwapToPRG0_7FFC5(); if (_to != 0xC351) return;
        From(0xC354); At_7D293(); if (_to != 0xC354) return;
        From(0xC357); Go(0xAA08); if (_to != 0xC357) return;
        ResetNumberOfLivesTo3_7C358(); return;
    }

    private void ResetNumberOfLivesTo3_7C358()
    {
        A = 0x03;
        R[0x700] = A;
        R[0x760]++;
        _n = _z = R[0x760];
        At_7C360(); return;
    }

    private void At_7C360()
    {
        R[0x76C]++;
        _n = _z = R[0x76C];
        Back();
        return;
    }

    private void At_7C364()
    {
        From(0xC366); At_7D168(); if (_to != 0xC366) return;
        From(0xC369);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void At_7C376()
    {
        From(0xC378); At_7C388(); if (_to != 0xC378) return;
        Go(0x8B50);
        return;
    }

    private void At_7C37C()
    {
        From(0xC37E); At_7C388(); if (_to != 0xC37E) return;
        Go(0x8B69);
        return;
    }

    private void At_7C382()
    {
        From(0xC384); At_7C388(); if (_to != 0xC384) return;
        Go(0x8BBF);
        return;
    }

    private void At_7C388()
    {
        A = 0x05;
        _n = _z = A;
        SwapPRG_7FFCC();
        return;
    }

    private void At_7C38D()
    {
        From(0xC38F); At_7D168(); if (_to != 0xC38F) return;
        From(0xC392);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void At_7C397()
    {
        From(0xC399); At_7D15C(); if (_to != 0xC399) return;
        From(0xC39C);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void At_7C3A5()
    {
        A = 0x0C;
        R[0x725] = A;
        A = 0x00;
        R[0x760] = A;
        R[0x726]++;
        _n = _z = R[0x726];
        At_7C3E2();
        return;
    }

    private void LoadLivesRemainingScreen_7C3B5()
    {
        A = R[0x76E];
        _n = _z = A;
        From(0xC3BA); SwapCHR_7FFB1(); if (_to != 0xC3BA) return;
        From(0xC3BD); EraseNameTables0and1SetScrollTo00_7D266(); if (_to != 0xC3BD) return;
        Y = 0x13;
    LC3C0:
        A = Read(0x6958 + Y);
        R[0x302 + Y] = A;
        Y--;
        if (Y < 0x80) goto LC3C0;
        Y = 0x07;
    LC3CB:
        A = Read(0x07A1 + Y);
        R[0x305 + Y] = A;
        Y--;
        if (Y < 0x80) goto LC3CB;
        A = R[0x700];
        C = false;
        Add(0xD0);
        R[0x314] = A;
        A = 0x70;
        _n = _z = A;
        R[0x501] = A;
        At_7C3E2(); return;
    }

    private void At_7C3E2()
    {
        R[0x738]++;
        _n = _z = R[0x738];
        Back();
        return;
    }

    private void At_7C3E6()
    {
        A = 0x00;
        _n = _z = A;
        R[0x726] = A;
        if (_z == 0) { At_7C3E2(); return; }
        At_7C3ED(); return;
    }

    private void At_7C3ED()
    {
        A = R[0x501];
        _n = _z = A;
        if (A != 0) { At_7C3F5(); return; }
        R[0x736]++;
        _n = _z = R[0x736];
        At_7C3F5(); return;
    }

    private void At_7C3F5()
    {
        A = 0x50;
        R[0x29] = A;
        A = 0x78;
        R[0xCC] = A;
        A = 0x03;
        R[0x80] = A;
        A = (byte)(A >> 1);
        R[0x9F] = A;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _n = _z = A;
        R[0xC8] = A;
        R[0x13] = A;
        R[0x11] = A;
        R[0x90] = A;
        At_7EC02();
        return;
    }

    private void At_7C410()
    {
        From(0xC412); At_7D15C(); if (_to != 0xC412) return;
        From(0xC415);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void At_7C41E()
    {
        A = R[0x501];
        _n = _z = A;
        if (A != 0) goto LC446;
        A = 0x02;
        Y = R[0x707];
        if (Y == 0) goto LC435;
        C = Y >= 0x03;
        if (Y >= 0x03) goto LC436;
        Y = R[0x56B];
        C = Y >= 0x07;
        if (Y != 0x07) goto LC436;
    LC435:
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
    LC436:
        R[0x75F] = A;
        A = 0x01;
        R[0x76C] = A;
        R[0x76D] = A;
        A = 0x07;
        _n = _z = A;
        R[0x736] = A;
    LC446:
        At_7C3F5();
        return;
    }

    private void At_7C4A4()
    {
        At_7C722();
        return;
    }

    private void LoadPlace()
    {
        A = 0x30;
        Write(0x2000, A);
        A = 0x0E;
        _n = _z = A;
        From(0xC4D4); ConfigureMMC1_7FF9D(); if (_to != 0xC4D4) return;
        From(0xC4D7); SwapToSavedPRG_7FFC9(); if (_to != 0xC4D7) return;
        A = R[0xFF];
        _n = _z = A;
        Write(0x2000, A);
        From(0xC4DF); SetMemory3004FFAnd00DFToZero_7D29C(); if (_to != 0xC4DF) return;
        R[0x0FD] = A;
        R[0x747] = A;
        R[0x72A] = A;
        R[0x72B] = A;
        R[0x732] = A;
        R[0x734] = A;
        R[0x733] = A;
        R[0x735] = A;
        R[0x763] = A;
        R[0x764] = A;
        Y = R[0x707];
        if (Y != 0) goto LC50C;
        A = R[0x706];
        if (A != 0x01) goto LC50C;
        Y = 0x04;
    LC50C:
        A = Read(0xC4BD + Y);
        Y = A;
        A = Read(0xC4C3 + Y);
        R[0x00] = A;
        A = Read(0xC4C4 + Y);
        R[0x01] = A;
        A = Read(0xC4C7 + Y);
        R[0x02] = A;
        A = Read(0xC4C8 + Y);
        R[0x03] = A;
        A = R[0x561];
        A = (byte)(A << 1);
        Y = A;
        A = Read(Word(0x00) + Y);
        R[0xD4] = A;
        A = Read(Word(0x02) + Y);
        R[0xD6] = A;
        Y++;
        A = Read(Word(0x00) + Y);
        R[0xD5] = A;
        A = Read(Word(0x02) + Y);
        R[0xD7] = A;
        A = R[0x75A];
        Push(A);
        C = A >= 0x02;
        if (A < 0x02) goto LC551;
        Y = 0x00;
        A = R[0xD6];
        C = false;
        Add(Read(Word(0xD6) + Y));
        R[0xD6] = A;
        A = R[0xD7];
        Add(0x00);
        R[0xD7] = A;
    LC551:
        A = Pull();
        if (A == 0) goto LC568;
        Y = 0x01;
    LC556:
        A = Y;
        Y = 0x00;
        C = A >= Read(Word(0xD6) + Y);
        if (C) goto LC568;
        Y = A;
        A = Read(Word(0xD6) + Y);
        A &= 0x7F;
        Write(Word(0xD6) + Y, A);
        Y++;
        Y++;
        if (Y != 0) goto LC556;
    LC568:
        X = 0x40;
        Y = 0x02;
        A = Read(Word(0xD4) + Y);
        A &= 0x70;
        if (A != 0) goto LC574;
        X = 0x42;
    LC574:
        Y = 0xD0;
        R[0x00] = Y;
        A = X;
    LC579:
        Y = R[0x00];
        Write(0x5FFF + Y, A);
        Write(0x60CF + Y, A);
        Write(0x619F + Y, A);
        Write(0x626F + Y, A);
        R[0x00]--;
        if (R[0x00] != 0) goto LC579;
        Y = 0x03;
        A = Read(Word(0xD4) + Y);
        R[0x7AF] = A;
        A = 0x00;
        R[0x72F] = A;
        R[0x10A] = A;
        Y = 0x03;
        A = Read(Word(0xD4) + Y);
        A &= 0x07;
        _n = _z = A;
        if (A == 0) goto LC5C2;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        X = A;
        X--;
        X--;
        A = R[0xD4];
        Push(A);
        A = R[0xD5];
        Push(A);
        A = Read(0x8000 + X);
        R[0xD4] = A;
        A = Read(0x8001 + X);
        _n = _z = A;
        R[0xD5] = A;
        From(0xC5B8); ProcessMapData_7C755(); if (_to != 0xC5B8) return;
        From(0xC5BB); At_7C89D(); if (_to != 0xC5BB) return;
        A = Pull();
        R[0xD5] = A;
        A = Pull();
        _n = _z = A;
        R[0xD4] = A;
    LC5C2:
        From(0xC5C4); ProcessMapData_7C755(); if (_to != 0xC5C4) return;
        Y = 0x01;
        A = Read(Word(0xD4) + Y);
        A &= 0x1C;
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        X = A;
        Y--;
        R[0x717] = Y;
        A = Read(0xC4AF + X);
        _n = _z = A;
        R[0x10A] = A;
        if (_z == 0) goto LC5F9;
    LC5DA:
        From(0xC5DC); SetRamAddyForObject0E0F_7C947(); if (_to != 0xC5DC) return;
        Y = R[0x10A];
    LC5E0:
        A = R[0x00];
        A = Read(0xC4A7 + X);
        Write(Word(0x0E) + Y, A);
        A = R[0x00];
        Y++;
        A = Y;
        A &= 0x0F;
        if (A != 0) goto LC5E0;
        R[0x717]++;
        A = R[0x717];
        C = A >= 0x04;
        _n = _z = (byte)(A - 0x04);
        if (A != 0x04) goto LC5DA;
    LC5F9:
        From(0xC5FB); At_7C89D(); if (_to != 0xC5FB) return;
        A = 0x03;
        R[0x71B] = A;
        A = (byte)(A >> 1);
        R[0x71F] = A;
        R[0x720] = A;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        R[0x71C] = A;
        R[0x721] = A;
        R[0x740] = A;
        Y = R[0x75C];
        A = 0x0F;
        R[0x722] = A;
        A = Read(0x697B + Y);
        R[0x732] = A;
        R[0x733] = A;
        A = Read(0x6982 + Y);
        _n = _z = A;
        R[0x734] = A;
        R[0x735] = A;
        At_7C722();
        return;
    }

    private void At_7C62F()
    {
        A = R[0x76E];
        _n = _z = A;
        From(0xC634); SwapCHR_7FFB1(); if (_to != 0xC634) return;
        From(0xC637); SwapToPRG0_7FFC5(); if (_to != 0xC637) return;
        Go(0x8CE1);
        return;
    }

    private void At_7C63E()
    {
        R[0x736]++;
        _n = _z = R[0x736];
        At_7C68A();
        return;
    }

    private void TakeElevatorExit_7C644()
    {
        From(0xC646); SwapToSavedPRG_7FFC9(); if (_to != 0xC646) return;
        A = R[0x561];
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        AddOnly(0x01);
        Y = R[0x743];
        C = Y >= 0x08;
        if (Y != 0x08) goto LC657;
        AddOnly(0x00);
    LC657:
        Y = A;
        A = Read(0x6AFC + Y);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        R[0x561] = A;
        A = Read(0x6AFC + Y);
        A &= 0x03;
        R[0x3B] = A;
        R[0x72A] = A;
        C = false;
        AddOnly(0x01);
        R[0x733] = A;
        C = true;
        Sub(0x02);
        C = A >= 0xFF;
        _n = _z = (byte)(A - 0xFF);
        if (A != 0xFF) goto LC679;
        A = 0x03;
        _n = _z = A;
    LC679:
        R[0x732] = A;
        At_7C67C(); return;
    }

    private void At_7C67C()
    {
        X = 0x04;
        _n = _z = X;
        R[0x75C] = X;
        From(0xC683); At_7C690(); if (_to != 0xC683) return;
        R[0x705]++;
        _n = _z = R[0x705];
        At_7C722();
        return;
    }

    private void At_7C68A()
    {
        From(0xC68C); SwapToPRG0_7FFC5(); if (_to != 0xC68C) return;
        At_7C67C();
        return;
    }

    private void At_7C690()
    {
        A = R[0xFD];
        A &= 0xF0;
        Write(0x69B3 + X, A);
        A = R[0x71F];
        Write(0x69BA + X, A);
        A = R[0x72C];
        A &= 0xF0;
        Write(0x69AC + X, A);
        Push(A);
        C = true;
        Sub(0x60);
        _n = _z = A;
        Push(Flags);
        A |= 0x10;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        Write(0x6997 + X, A);
        A &= 0x0E;
        Write(0x6982 + X, A);
        A = R[0x72A];
        Write(0x69A5 + X, A);
        Flags = Pull();
        SubOnly(0x00);
        A &= 0x03;
        Write(0x6989 + X, A);
        Write(0x697B + X, A);
        A = Pull();
        C = false;
        Add(0x60);
        _n = _z = A;
        Push(Flags);
        A &= 0xE0;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        Write(0x699E + X, A);
        A = R[0x72A];
        Flags = Pull();
        Add(0x01);
        A &= 0x03;
        Write(0x6990 + X, A);
        A = R[0x3B];
        R[0x5CC + X] = A;
        A = R[0x4D];
        A &= 0xF0;
        _n = _z = A;
        R[0x5D3 + X] = A;
        At_7C6EE(); return;
    }

    private void At_7C6EE()
    {
        Back();
        return;
    }

    private void RelatedToLinkFalling_7C6EF()
    {
        R[0x704]++;
        A = 0x01;
        R[0x19] = A;
        A = 0x10;
        R[0x29] = A;
        A = 0x02;
        Y = R[0x707];
        if (Y != 0) goto LC702;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
    LC702:
        R[0x75F] = A;
        A = 0x01;
        _n = _z = A;
        R[0xEE] = A;
        At_7C72D();
        return;
    }

    private void At_7C70C()
    {
        A = R[0x71F];
        R[0x720] = A;
        A = 0x09;
        _n = _z = A;
        R[0x736] = A;
        At_7E030();
        return;
    }

    private void FlashingEffectLengthWhenLinkDies_7C71A()
    {
        A = 0x07;
        _n = _z = A;
        R[0x50E] = A;
        At_7C72D();
        return;
    }

    private void At_7C722()
    {
        A = 0x00;
        R[0x73D] = A;
        R[0x726]++;
        _n = _z = R[0x726];
        At_7CF05();
        return;
    }

    private void At_7C72D()
    {
        A = 0x00;
        _n = _z = A;
        R[0x726] = A;
        At_7CF05();
        return;
    }

    private void ProcessMapData_7C755()
    {
        A = 0x00;
        R[0x10A] = A;
        R[0x10B] = A;
        R[0x717] = A;
        Y = 0x02;
        A = Read(Word(0xD4) + Y);
        A &= 0x0F;
        R[0x731] = A;
        A = Read(Word(0xD4) + Y);
        A &= 0x80;
        R[0x486] = A;
        A = Read(Word(0xD4) + Y);
        A &= 0x70;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        R[0x10C] = A;
        A = 0x04;
        _n = _z = A;
        R[0x72F] = A;
        From(0xC782); SetAddyForAreaLayerTilesUsing10C_7C819(); if (_to != 0xC782) return;
        Y = 0x00;
        A = Read(Word(0xD4) + Y);
        R[0x72E] = A;
    LC78A:
        Y = R[0x72F];
    LC78D:
        A = Read(Word(0xD4) + Y);
        _n = _z = A;
        R[0x730] = A;
        From(0xC794); At_7C95C(); if (_to != 0xC794) return;
    LC795:
        A = R[0x10B];
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _n = _z = A;
        R[0x717] = A;
        From(0xC7A1); SetRamAddyForObject0E0F_7C947(); if (_to != 0xC7A1) return;
        A = R[0x10A];
        C = A >= R[0x10B];
        _n = (byte)(A - R[0x10B]);
        if (A == R[0x10B]) goto LC7C6;
        if (_n < 0x80) goto LC7F0;
        Y++;
        A = Read(Word(0xD4) + Y);
        if (A != 0x0F) goto LC7B4;
        Y++;
    LC7B4:
        Y++;
        C = Y >= R[0x72E];
        if (!C) goto LC78D;
        Y--;
        A = Read(Word(0xD4) + Y);
        C = A >= 0x0F;
        if (A != 0x0F) goto LC7C2;
        Y--;
    LC7C2:
        Y--;
        goto LC7F0;
    LC7C6:
        A = R[0x730];
        A &= 0xF0;
        C = A >= 0xD0;
        if (A != 0xD0) goto LC7E2;
        Y++;
        A = Read(Word(0xD4) + Y);
        Push(A);
        A &= 0x0F;
        R[0x731] = A;
        A = Pull();
        A &= 0x80;
        R[0x486] = A;
        Y++;
        goto LC7F0;
    LC7E2:
        C = Y >= R[0x72E];
        if (C) goto LC7F0;
        Y++;
        A = Read(Word(0xD4) + Y);
        C = A >= 0x0F;
        if (A != 0x0F) goto LC7EF;
        Y++;
    LC7EF:
        Y++;
    LC7F0:
        R[0x72F] = Y;
        A = R[0x10B];
        A &= 0x0F;
        _n = _z = A;
        R[0x0A] = A;
        From(0xC7FC); At_7C82B(); if (_to != 0xC7FC) return;
        R[0x10B]++;
        A = R[0x10B];
        C = A >= 0x40;
        _n = _z = (byte)(A - 0x40);
        if (A == 0x40) goto LC818;
        A = R[0x10A];
        C = A >= R[0x10B];
        _n = (byte)(A - R[0x10B]);
        if (_n < 0x80) goto LC812;
        goto LC78A;
    LC812:
        Y = R[0x72F];
        goto LC795;
    LC818:
        Back();
        return;
    }

    private void SetAddyForAreaLayerTilesUsing10C_7C819()
    {
        A = R[0x707];
        _n = _z = A;
        From(0xC81E);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void At_7C82B()
    {
        A = R[0x731];
        A = (byte)(A << 1);
        Y = A;
        X = 0x05;
        A = R[0x486];
        if (A == 0) goto LC844;
        A = R[0x0A];
        A |= 0x20;
        R[0x0A] = A;
        A = 0x38;
        X = 0x03;
        goto LC846;
    LC844:
        A = 0xE0;
    LC846:
        R[0x10E] = A;
        R[0x10F] = X;
    LC84C:
        R[0x08] = Y;
        X = R[0x10F];
        A = Read(0xC735 + Y);
        A &= R[0x10E];
        if (X == 0x00) goto LC85F;
    LC85B:
        A = (byte)(A >> 1);
        X--;
        if (X != 0) goto LC85B;
    LC85F:
        Y = A;
        A = Read(Word(0x0C) + Y);
        R[0x0B] = A;
        Y = R[0x0A];
        if (A == 0x40) goto LC878;
        if (A != 0x42) goto LC874;
        A = Read(Word(0x0E) + Y);
        if (A != 0x40) goto LC878;
    LC874:
        A = R[0x0B];
        Write(Word(0x0E) + Y, A);
    LC878:
        A = Y;
        C = false;
        Add(0x10);
        R[0x0A] = A;
        Y = R[0x08];
        C = (R[0x10E] & 1) != 0;
        R[0x10E] = (byte)(R[0x10E] >> 1);
        R[0x10F]--;
        if (R[0x10F] < 0x80) goto LC84C;
        X = 0x05;
        Y++;
        A = Y;
        A &= 0x01;
        if (A != 0) goto LC844;
        Y = R[0x0A];
        A = R[0x10D];
        Write(Word(0x0E) + Y, A);
        A = Y;
        A &= 0x0F;
        _n = _z = A;
        R[0x0A] = A;
        Back();
        return;
    }

    private void At_7C89D()
    {
        A = 0x00;
        R[0x717] = A;
        R[0x10A] = A;
        R[0x757] = A;
        R[0x758] = A;
        Y = A;
        A = Read(Word(0xD4) + Y);
        R[0x72E] = A;
        Y++;
        A = Read(Word(0xD4) + Y);
        A &= 0x60;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        R[0xD1] = A;
        A = 0x04;
        R[0x72F] = A;
        Y = R[0x72F];
    LC8C5:
        A = Read(Word(0xD4) + Y);
        _n = _z = A;
        R[0x730] = A;
        From(0xC8CC); CheckForSkipObjectE0_7C988(); if (_to != 0xC8CC) return;
        Y++;
        A = Read(Word(0xD4) + Y);
        R[0x731] = A;
        Y++;
        _n = _z = Y;
        R[0x72F] = Y;
        From(0xC8D9); At_7C95F(); if (_to != 0xC8D9) return;
        A = R[0x730];
        A &= 0xF0;
        C = A >= 0xD0;
        if (A != 0xD0) goto LC8E9;
        T = R[0x72E];
        C = Y >= T;
        _n = _z = (byte)(Y - T);
        if (_z != 0) goto LC8C5;
        Back();
        return;
    LC8E9:
        A = R[0x731];
        A &= 0xF0;
        _n = _z = A;
        if (A == 0) goto LC8F6;
        From(0xC8F2); At_7C912(); if (_to != 0xC8F2) return;
        goto LC909;
    LC8F6:
        A = R[0x731];
        C = A >= 0x0F;
        _n = _z = (byte)(A - 0x0F);
        if (A != 0x0F) goto LC906;
        From(0xC8FF); At_7C9A5(); if (_to != 0xC8FF) return;
        R[0x72F]++;
        goto LC909;
    LC906:
        From(0xC908); SetAddressForSmallObject_7C927(); if (_to != 0xC908) return;
    LC909:
        Y = R[0x72F];
        T = R[0x72E];
        C = Y >= T;
        _n = _z = (byte)(Y - T);
        if (_z != 0) goto LC8C5;
        Back();
        return;
    }

    private void At_7C912()
    {
        X = R[0x731];
        A = R[0x707];
        _n = _z = A;
        From(0xC91A);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void SetAddressForSmallObject_7C927()
    {
        X = R[0x731];
        A = R[0x707];
        _n = _z = A;
        From(0xC92F);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void SetRAMAddressForObject0E0F_7C944()
    {
        Y = R[0x730];
        _n = _z = Y;
        SetRamAddyForObject0E0F_7C947(); return;
    }

    private void SetRamAddyForObject0E0F_7C947()
    {
        A = Y;
        Push(A);
        A = R[0x717];
        A &= 0x03;
        Y = A;
        A = Read(0xC93C + Y);
        R[0x0E] = A;
        A = Read(0xC940 + Y);
        R[0x0F] = A;
        A = Pull();
        Y = A;
        _n = _z = Y;
        Back();
        return;
    }

    private void At_7C95C()
    {
        From(0xC95E); CheckForSkipObjectE0_7C988(); if (_to != 0xC95E) return;
        At_7C95F(); return;
    }

    private void At_7C95F()
    {
        A = R[0x730];
        A &= 0x0F;
        C = false;
        Add(R[0x10A]);
        R[0x10A] = A;
        A &= 0x0F;
        Push(A);
        A = R[0x730];
        A &= 0xF0;
        R[0x730] = A;
        A = Pull();
        A |= R[0x730];
        R[0x730] = A;
        A = R[0x10A];
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _n = _z = A;
        R[0x717] = A;
        Back();
        return;
    }

    private void CheckForSkipObjectE0_7C988()
    {
        A = R[0x730];
        A &= 0xF0;
        C = A >= 0xE0;
        _n = _z = (byte)(A - 0xE0);
        if (A != 0xE0) goto LC9A4;
        A = R[0x730];
        A &= 0x03;
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        R[0x10A] = A;
        Y++;
        Y++;
        A = Read(Word(0xD4) + Y);
        _n = _z = A;
        R[0x730] = A;
    LC9A4:
        Back();
        return;
    }

    private void At_7C9A5()
    {
        X = 0x05;
    LC9A7:
        A = R[(byte)(0xB6 + X)];
        if (A == 0) goto LC9AF;
        X--;
        if (X < 0x80) goto LC9A7;
        X++;
    LC9AF:
        R[0x10] = X;
        A = R[0x717];
        R[(byte)(0x3C + X)] = A;
        X = A;
        _n = _z = X;
        From(0xC9B9); At_7C2A6(); if (_to != 0xC9B9) return;
        X = R[0x10];
        C = A >= 0x00;
        _n = _z = (byte)(A - 0x00);
        if (A == 0x00) goto LC9E9;
        R[(byte)(0xBC + X)] = (byte)(R[(byte)(0xBC + X)] >> 1 | (C ? 0x80 : 0));
        A = R[0x730];
        Push(A);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        C = false;
        AddOnly(0x03);
        R[(byte)(0x4E + X)] = A;
        A = Pull();
        A &= 0xF0;
        C = false;
        Add(0x20);
        R[(byte)(0x2A + X)] = A;
        A = 0x01;
        R[(byte)(0x1A + X)] = A;
        R[(byte)(0xB6 + X)] = A;
        R[(byte)(0xA1 + X)] = A;
        R[0x57E + X] = A;
        Y = R[0x72F];
        A = Read(Word(0xD4) + Y);
        _n = _z = A;
        R[(byte)(0xAF + X)] = A;
    LC9E9:
        Back();
        return;
    }

    private void At_7C9EE()
    {
        From(0xC9F0); SwapToPRG0_7FFC5(); if (_to != 0xC9F0) return;
        A = 0x0A;
        _n = _z = A;
        R[0x80] = A;
        From(0xC9F7); LinksDisplayRoutine_7EBF0(); if (_to != 0xC9F7) return;
        A = R[0x12];
        A &= 0x03;
        X = A;
        A = Read(0xC9EA + X);
        Write(0x696F, A);
        A = R[0x50E];
        if (A != 0) goto LCA15;
        A = 0x0F;
        Write(0x696F, A);
        A = 0x10;
        _n = _z = A;
        From(0xCA11); SwapCHR_7FFB1(); if (_to != 0xCA11) return;
        R[0x736]++;
    LCA15:
        A = 0x04;
        _n = _z = A;
        At_7CA17(); return;
    }

    private void At_7CA17()
    {
        R[0x725] = A;
        Back();
        return;
    }

    private void At_7CA1B()
    {
        From(0xCA1D);
        JmpToRoutineAtIndex073DInTableAddressFromTheTopO_7D382();
        return;
    }

    private void At_7CA24()
    {
        X = 0x01;
        _n = _z = X;
    LCA26:
        From(0xCA28); LCB18FillHpOrMpToFullProvideXRegisterMaybe_7CB18(); if (_to != 0xCA28) return;
        X--;
        _n = _z = X;
        if (X < 0x80) goto LCA26;
        A = 0x00;
        R[0x74C] = A;
        R[0x524] = A;
        R[0x525] = A;
        R[0xDE] = A;
        R[0x48D] = A;
        Y = 0x05;
    LCA3E:
        R[0x5C3 + Y] = A;
        Y--;
        if (Y < 0x80) goto LCA3E;
        R[0x700]--;
        _z = R[0x700];
        if (_z != 0) goto LCA6C;
        A = 0x02;
        R[0xE9] = A;
        A = 0xF0;
        R[0x501] = A;
        R[0x726]++;
        R[0x73D]++;
        A = 0x09;
        _n = _z = A;
        From(0xCA5C); At_7CA17(); if (_to != 0xCA5C) return;
        A = 0x00;
        _n = _z = A;
        R[0x775] = A;
        R[0x776] = A;
        R[0x756] = A;
        R[0x755] = A;
        Back();
        return;
    LCA6C:
        A = 0x06;
        _n = _z = A;
        R[0x76C] = A;
        At_7CA71(); return;
    }

    private void At_7CA71()
    {
        Back();
        return;
    }

    private void At_7CA72()
    {
        A = 0x00;
        R[0x726] = A;
        A = R[0xF7];
        A &= 0x10;
        _n = _z = A;
        if (A != 0) goto LCA82;
        A = R[0x501];
        _n = _z = A;
        if (A != 0) { At_7CA71(); return; }
    LCA82:
        At_7CF05();
        return;
    }

    private void At_7CA85()
    {
        A = R[0xF7];
        A &= 0x30;
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        R[0x00] = A;
        A = R[0x744];
        A &= 0x30;
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        C = A >= R[0x00];
        _n = _z = (byte)(A - R[0x00]);
        if (A == R[0x00]) goto LCAF6;
        _n = R[0x00];
        _z = (byte)(R[0x00] & A);
        V = (R[0x00] & 0x40) != 0;
        if (!V) goto LCAF7;
        A = R[0x79F];
        C = A >= 0xFF;
        if (A == 0xFF) goto LCAA6;
        R[0x79F]++;
    LCAA6:
        X = 0x0F;
        A = 0x00;
    LCAAA:
        R[(byte)(0xE0 + X)] = A;
        X--;
        if (X < 0x80) goto LCAAA;
        Y = 0xC0;
    LCAB1:
        Write(0x0700 + Y, A);
        Y++;
        if (Y != 0) goto LCAB1;
        A = R[0x488];
        _n = _z = A;
        if (A == 0) goto LCAC4;
        A = 0x40;
        _n = _z = A;
        R[0x7B0] = A;
        At_7CF05();
        return;
    LCAC4:
        R[0x775] = A;
        R[0x776] = A;
        R[0x756] = A;
        R[0x755] = A;
        From(0xCAD2); FUNCTIONCONVERT706And707ToRx5plusW_7CF30(); if (_to != 0xCAD2) return;
        C = A >= 0x0F;
        _n = _z = (byte)(A - 0x0F);
        if (A == 0x0F) goto LCADE;
        A = 0x00;
        Y = 0x01;
        _n = _z = Y;
        goto LCAF0;
    LCADE:
        From(0xCAE0); ResetNumberOfLivesTo3_7C358(); if (_to != 0xCAE0) return;
        A = 0x00;
        R[0x561] = A;
        R[0x701] = A;
        R[0x75C] = A;
        A = 0x01;
        Y = 0x02;
        _n = _z = Y;
    LCAF0:
        R[0x76C] = A;
        R[0x75F] = Y;
    LCAF6:
        Back();
        return;
    LCAF7:
        if (_n < 0x80) goto LCAF6;
        A = 0x10;
        R[0xEF] = A;
        Y = 0x06;
    LCAFF:
        A = Read(0x6974 + Y);
        R[0x302 + Y] = A;
        Y--;
        if (Y < 0x80) goto LCAFF;
        A = R[0x488];
        A ^= 0x01;
        R[0x488] = A;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Y = A;
        A = 0xFA;
        _n = _z = A;
        R[0x305 + Y] = A;
        Back();
        return;
    }

    private void LCB18FillHpOrMpToFullProvideXRegisterMaybe_7CB18()
    {
        A = Read(0x0783 + X);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        C = true;
        Sub(0x01);
        _n = _z = A;
        Write(0x0773 + X, A);
        Back();
        return;
    }

    private void At_7CB27()
    {
        A = 0x0E;
        _n = _z = A;
        R[0x76E] = A;
        From(0xCB2E); At_7C388(); if (_to != 0xCB2E) return;
        At_7C360();
        return;
    }

    private void At_7CB35()
    {
        From(0xCB37); SwapToSavedPRG_7FFC9(); if (_to != 0xCB37) return;
        Y = R[0x748];
        C = Y >= 0xFF;
        if (Y != 0xFF) goto LCB42;
        goto LCC0F;
    LCB42:
        A = R[0x706];
        if (A != 0) goto LCB4B;
        C = Y >= 0x00;
        _n = _z = (byte)(Y - 0x00);
        if (Y == 0x00) { At_7CB59(); return; }
    LCB4B:
        A = R[0x7AC];
        A |= R[0x7AA];
        A |= R[0x7AD];
        _n = _z = A;
        if (A != 0) { At_7CB59(); return; }
        From(0xCB58); MuteMusicWhenLoadingBetweenAreas_7D03D(); if (_to != 0xCB58) return;
        At_7CB59(); return;
    LCC0F:
        Y = R[0x706];
        A = R[0x73];
        C = A >= Read(0xCB32 + Y);
        A = 0x00;
        A = (byte)(A << 1 | (C ? 1 : 0));
        R[0x00] = A;
        A = R[0x563];
        C = true;
        SubOnly(0x04);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Add(R[0x00]);
        Y = A;
        A = Read(0x8409 + Y);
        Y = 0x3E;
        Write(0x6A7E + Y, A);
        A = R[0x73];
        Write(0x6A00 + Y, A);
        A = R[0x74];
        _n = _z = A;
        Write(0x6A3F + Y, A);
        From(0xCC3A); At_7CB59(); if (_to != 0xCC3A) return;
        A = 0x00;
        _n = _z = A;
        R[0x75F] = A;
        At_7CC40(); return;
    }

    private void At_7CB59()
    {
        A = Read(0x6A3F + Y);
        A &= 0xC0;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        _c = (A & 0x80) != 0;
        A = (byte)(A << 1 | (C ? 1 : 0));
        C = _c;
        A = (byte)(A << 1 | (C ? 1 : 0));
        R[0x00] = A;
        A = Y;
        C = true;
        Sub(R[0x00]);
        R[0x748] = A;
        A = Read(0x6A00 + Y);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        if (!C) goto LCBB8;
        A = 0x00;
        _n = _z = A;
        R[0x7DB] = A;
        From(0xCB77); GetAreaCodeEnterCodeAndDirection_7CC97(); if (_to != 0xCB77) return;
        A = R[0x748];
        C = true;
        SubOnly(0x2C);
        A = (byte)(A >> 1);
        R[0x56B] = A;
        A = R[0x748];
        C = true;
        Sub(0x34);
        R[0x56C] = A;
        A = R[0x706];
        R[0x70A] = A;
        A = Read(0x6ABD + Y);
        Push(A);
        A &= 0x03;
        _z = A;
        R[0x706] = A;
        if (_z == 0) goto LCBA5;
        A = R[0x56B];
        C = false;
        Add(0x04);
        R[0x56B] = A;
    LCBA5:
        A = Pull();
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        A &= 0x07;
        _z = A;
        R[0x707] = A;
        if (_z != 0) goto LCBB2;
        R[0x709]++;
    LCBB2:
        A = 0x00;
        _n = _z = A;
        R[0x736] = A;
        Back();
        return;
    LCBB8:
        A = R[0x706];
        A |= R[0x707];
        A |= R[0x748];
        _n = _z = A;
        if (A == 0) goto LCBCD;
        A = R[0x7AC];
        _n = _z = A;
        if (A != 0) goto LCBCD;
        A = 0x04;
        _n = _z = A;
        R[0x75F] = A;
    LCBCD:
        From(0xCBCF); GetAreaCodeEnterCodeAndDirection_7CC97(); if (_to != 0xCBCF) return;
        A = Read(0x6ABD + Y);
        A &= 0x60;
        if (A == 0) goto LCBF2;
        A &= 0x20;
        if (A != 0) goto LCBF8;
        A = R[0x562];
        C = A >= 0x04;
        if (A < 0x04) goto LCBE4;
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
    LCBE4:
        A &= 0x01;
        A ^= 0x01;
        _z = A;
        R[0x701] = A;
        if (_z == 0) goto LCBEF;
        A = 0x03;
    LCBEF:
        R[0x75C] = A;
    LCBF2:
        R[0x736]++;
        _n = _z = R[0x736];
        At_7CC40();
        return;
    LCBF8:
        A = 0x01;
        R[0x701] = A;
        A = R[0x75F];
        C = A >= 0x01;
        _n = _z = (byte)(A - 0x01);
        if (A != 0x01) goto LCBF2;
        R[0x75C] = A;
        From(0xCC09); At_7CC50(); if (_to != 0xCC09) return;
        A = 0x11;
        _n = _z = A;
        At_7CC85();
        return;
    }

    private void At_7CC40()
    {
        A = Read(0x6ABD + Y);
        A &= 0x20;
        if (A != 0) goto LCC89;
        A = R[0x75C];
        if (A == 0) goto LCC89;
        C = A >= 0x03;
        _n = _z = (byte)(A - 0x03);
        if (A == 0x03) goto LCC89;
        At_7CC50(); return;
    LCC89:
        A = Read(0x6ABD + Y);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        _n = _z = A;
        if (!C) { At_7CC88(); return; }
        A = 0x01;
        _n = _z = A;
        R[0x75C] = A;
        At_7CC50();
        return;
    }

    private void At_7CC50()
    {
        A &= 0x01;
        R[0x701] = A;
        A = 0x70;
        R[0x4D] = A;
        X = 0x0B;
        R[0x734] = X;
        X = 0x06;
        R[0x735] = X;
        X = 0x00;
        R[0xFD] = X;
        R[0x72C] = X;
        X = R[0x75C];
        R[0x3B] = X;
        R[0x72A] = X;
        X--;
        R[0x732] = X;
        X++;
        X++;
        R[0x733] = X;
        A = Read(0x6ABD + Y);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        A = 0x12;
        _n = _z = A;
        if (!C) { At_7CC85(); return; }
        A = 0x0C;
        _n = _z = A;
        At_7CC85(); return;
    }

    private void At_7CC85()
    {
        R[0x736] = A;
        At_7CC88(); return;
    }

    private void At_7CC88()
    {
        Back();
        return;
    }

    private void GetAreaCodeEnterCodeAndDirection_7CC97()
    {
        A = Read(0x6A7E + Y);
        Push(A);
        A &= 0x3F;
        R[0x561] = A;
        A = Pull();
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        _c = (A & 0x80) != 0;
        A = (byte)(A << 1 | (C ? 1 : 0));
        C = _c;
        _c = (A & 0x80) != 0;
        A = (byte)(A << 1 | (C ? 1 : 0));
        C = _c;
        A &= 0x03;
        R[0x75C] = A;
        A &= 0x01;
        _n = _z = A;
        R[0x701] = A;
        Back();
        return;
    }

    private void GoOutside_7CCB3()
    {
        goto LCCB3;
    LCCAF:
        A = 0x66;
        if (A != 0) goto LCCCC;
    LCCB3:
        A = 0x00;
        R[0x709] = A;
        R[0x75B] = A;
        Y = R[0x748];
        A = Read(0x6A00 + Y);
        if (A != 0) goto LCCCC;
        A = 0x3D;
        T = Read(0x6A3F + Y);
        C = A >= T;
        _z = (byte)(A - T);
        if (_z != 0) goto LCCAF;
        A = 0x51;
    LCCCC:
        A &= 0x7F;
        R[0x73] = A;
        A = Read(0x6A3F + Y);
        A &= 0x3F;
        R[0x74] = A;
        A = Read(0x6ABD + Y);
        A &= 0x40;
        _n = _z = A;
        if (A == 0) goto LCCF9;
        X = R[0x562];
        if (X >= 0x04) goto LCCFF;
        R[0x74]++;
        X = R[0x5F];
        A = Read(0x6A00 + Y);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        if (!C) goto LCCF2;
        X = R[0x562];
    LCCF2:
        X--;
        _n = _z = X;
        if (X == 0) goto LCCF9;
        R[0x74]--;
        R[0x74]--;
        _n = _z = R[0x74];
    LCCF9:
        From(0xCCFB); SwapToPRG0_7FFC5(); if (_to != 0xCCFB) return;
        At_7CF05();
        return;
    LCCFF:
        R[0x73]++;
        X = R[0x5F];
        A = Read(0x6A00 + Y);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        if (!C) goto LCD0F;
        A = R[0x562];
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        X = A;
    LCD0F:
        X--;
        _n = _z = X;
        if (X == 0) goto LCCF9;
        R[0x73]--;
        R[0x73]--;
        _n = _z = R[0x73];
        goto LCCF9;
    }

    private void At_7CD19()
    {
        From(0xCD1B); At_7D15C(); if (_to != 0xCD1B) return;
        From(0xCD1E);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void At_7CD40()
    {
        Y = R[0x707];
        A = Read(0xC4B7 + Y);
        C = A >= 0x01;
        _n = _z = (byte)(A - 0x01);
        if (A != 0x01) goto LCD59;
        Y = R[0x706];
        _n = _z = Y;
        if (Y == 0) goto LCD59;
        Y--;
        if (Y != 0) goto LCD57;
        Y = R[0x70A];
        _n = _z = Y;
        if (Y == 0) goto LCD59;
    LCD57:
        A = 0x02;
        _n = _z = A;
    LCD59:
        R[0x769] = A;
        From(0xCD5E); SwapPRG_7FFCC(); if (_to != 0xCD5E) return;
        A = R[0x769];
        Y = R[0x707];
        if (Y < 0x03) goto LCD78;
        A = R[0x706];
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        AddOnly(R[0x56C]);
        Y = A;
        A = Read(0xCD2A + Y);
        R[0x70B] = A;
    LCD78:
        A = (byte)(A << 1);
        R[0x76E] = A;
        Y = R[0x707];
        if (Y != 0) goto LCD8A;
        A = R[0x706];
        if (A != 0x01) goto LCD8A;
        Y = 0x04;
    LCD8A:
        A = Read(0xC4BD + Y);
        Y = A;
        A = Read(0xCD23 + Y);
        R[0x00] = A;
        A = Read(0xCD24 + Y);
        R[0x01] = A;
        Y = 0x00;
    LCD9A:
        A = Read(0x88A0 + Y);
        Write(0x7000 + Y, A);
        Y++;
        if (Y != 0) goto LCD9A;
    LCDA3:
        A = Read(0x89A0 + Y);
        Write(0x7100 + Y, A);
        Y++;
        if (Y != 0) goto LCDA3;
    LCDAC:
        A = Read(0x8AA0 + Y);
        Write(0x7200 + Y, A);
        Y++;
        if (Y != 0) goto LCDAC;
    LCDB5:
        A = Read(0x8BA0 + Y);
        Write(0x7300 + Y, A);
        Y++;
        if (Y != 0) goto LCDB5;
        X = R[0x706];
        A = Read(0xCD27 + X);
        X = A;
        A = Read(0x8508 + X);
        R[0x02] = A;
        A = Read(0x8509 + X);
        R[0x03] = A;
    LCDCF:
        A = Read(Word(0x02) + Y);
        Write(0x7C00 + Y, A);
        Y++;
        if (Y != 0) goto LCDCF;
        R[0x03]++;
    LCDD9:
        A = Read(Word(0x02) + Y);
        Write(0x7D00 + Y, A);
        Y++;
        if (Y != 0) goto LCDD9;
        R[0x03]++;
    LCDE3:
        A = Read(Word(0x02) + Y);
        Write(0x7E00 + Y, A);
        Y++;
        if (Y != 0) goto LCDE3;
        R[0x03]++;
    LCDED:
        A = Read(Word(0x02) + Y);
        Write(0x7F00 + Y, A);
        Y++;
        if (Y < 0x80) goto LCDED;
        Y = 0x00;
    LCDF7:
        A = Read(Word(0x00) + Y);
        Write(0x6A00 + Y, A);
        Y++;
        if (Y != 0) goto LCDF7;
        R[0x01]++;
    LCE01:
        A = Read(Word(0x00) + Y);
        Write(0x6B00 + Y, A);
        Y++;
        if (Y != 0) goto LCE01;
        R[0x01]++;
    LCE0B:
        A = Read(Word(0x00) + Y);
        Write(0x6C00 + Y, A);
        Y++;
        if (Y != 0x58) goto LCE0B;
        Y = 0x00;
    LCE17:
        A = Read(0x800E + Y);
        Write(0x7919 + Y, A);
        Y++;
        if (Y < 0xE0) goto LCE17;
        A = R[0x707];
        if (A < 0x03) goto LCE77;
        A = R[0x706];
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        AddOnly(R[0x56C]);
        Y = A;
        A = Read(0xCD35 + Y);
        Y = A;
        if (A == 0x60) goto LCE63;
        Push(A);
        Push(A);
        X = 0x00;
    LCE3E:
        A = Read(0x8470 + Y);
        Write(0x7919 + X, A);
        Y++;
        X++;
        if (X < 0x10) goto LCE3E;
        A = Pull();
        Y = A;
    LCE4C:
        A = Read(0xBF00 + Y);
        Write(0x7919 + X, A);
        Y++;
        X++;
        A = Y;
        A &= 0x0F;
        if (A != 0) goto LCE4C;
        A = Y;
        C = true;
        SubOnly(0x10);
        Y = A;
        if (X < 0x80) goto LCE4C;
        A = Pull();
    LCE63:
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        Y = A;
        X = 0x00;
    LCE68:
        A = Read(0x84D8 + Y);
        Write(0x79C5 + X, A);
        Write(0x79D5 + X, A);
        Y++;
        X++;
        if (X < 0x04) goto LCE68;
    LCE77:
        A = 0x00;
        R[0x00] = A;
        A = 0x94;
        R[0x01] = A;
        A = R[0x707];
        if (A != 0x04) goto LCE8E;
        A = 0x00;
        R[0x00] = A;
        A = 0xA9;
        R[0x01] = A;
    LCE8E:
        A = 0x00;
        R[0x02] = A;
        A = 0x6D;
        R[0x03] = A;
        A = 0xA1;
        R[0x04] = A;
        A = 0x02;
        R[0x05] = A;
        Y = 0x00;
    LCEA0:
        A = Read(Word(0x00) + Y);
        Write(Word(0x02) + Y, A);
        A = R[0x00];
        C = false;
        Add(0x01);
        R[0x00] = A;
        A = R[0x01];
        AddOnly(0x00);
        R[0x01] = A;
        A = R[0x02];
        C = false;
        Add(0x01);
        R[0x02] = A;
        A = R[0x03];
        AddOnly(0x00);
        R[0x03] = A;
        A = R[0x04];
        C = true;
        Sub(0x01);
        R[0x04] = A;
        A = R[0x05];
        Sub(0x00);
        R[0x05] = A;
        A |= R[0x04];
        if (A != 0) goto LCEA0;
        Y = R[0x707];
        Y--;
        C = Y >= 0x02;
        if (Y >= 0x02) goto LCEF6;
        Y = R[0x56B];
        Y--;
        C = Y >= 0x06;
        if (Y >= 0x06) goto LCEF6;
        A = Y;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Y = A;
        A = Read(0x9624 + Y);
        R[0x00] = A;
        A = Read(0x9625 + Y);
        R[0x01] = A;
        Y = 0x13;
    LCEEE:
        A = Read(Word(0x00) + Y);
        Write(0x6DE2 + Y, A);
        Y--;
        if (Y < 0x80) goto LCEEE;
    LCEF6:
        Y = R[0x707];
        if (Y != 0) goto LCF09;
        A = R[0x709];
        _n = _z = A;
        if (A != 0) { At_7CF05(); return; }
        A = 0x06;
        goto LCF0B;
    LCF09:
        A = 0x07;
    LCF0B:
        R[0x736] = A;
        A = 0x01;
        C = Y >= 0x02;
        _n = _z = (byte)(Y - 0x02);
        if (Y != 0x02) goto LCF1D;
        Y = R[0x56B];
        C = Y >= 0x07;
        _n = _z = (byte)(Y - 0x07);
        if (Y != 0x07) goto LCF1D;
        A = 0x08;
        _n = _z = A;
    LCF1D:
        R[0x75F] = A;
        Back();
        return;
    }

    private void At_7CF05()
    {
        R[0x736]++;
        _n = _z = R[0x736];
        Back();
        return;
    }

    private void LCF21SaveGameWhenChooseSAVEwhenDeadMaybe_7CF21()
    {
        A = 0x05;
        _n = _z = A;
        From(0xCF25); SwapPRG_7FFCC(); if (_to != 0xCF25) return;
        From(0xCF28); Go(0xB9CA); if (_to != 0xCF28) return;
        From(0xCF2B); SwapToSavedPRG_7FFC9(); if (_to != 0xCF2B) return;
        R[0x738]++;
        _n = _z = R[0x738];
        Back();
        return;
    }

    private void FUNCTIONCONVERT706And707ToRx5plusW_7CF30()
    {
        A = R[0x706];
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Add(R[0x706]);
        Add(R[0x707]);
        _n = _z = A;
        Back();
        return;
    }

    private void At_7CF3C()
    {
        From(0xCF3E); SwapToSavedPRG_7FFC9(); if (_to != 0xCF3E) return;
        From(0xCF41);
        JmpToRoutineAtIndex073DInTableAddressFromTheTopO_7D382();
        return;
    }

    private void TakeSideExit_7CF4C()
    {
        From(0xCF4E); RemoveAllSprites_7D24C(); if (_to != 0xCF4E) return;
        From(0xCF51); SwapToSavedPRG_7FFC9(); if (_to != 0xCF51) return;
        A = R[0x561];
        Y = R[0x707];
        if (Y != 0) goto LCF60;
        if (A < 0x1D) goto LCF60;
        A = 0x00;
    LCF60:
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Add(R[0x3B]);
        Y = A;
        A = Read(0x6AFC + Y);
        Push(A);
        A &= 0xFC;
        if (A != 0xFC) goto LCFB2;
        A = Pull();
        A &= 0x03;
        C = false;
        Add(R[0x748]);
        R[0x748] = A;
        Y = 0x00;
        R[0x7FF] = Y;
        R[0x5E9] = Y;
        Y = 0x90;
        Write(0x4000, Y);
        A = 0x01;
        Y = R[0x707];
        _n = _z = Y;
        if (Y == 0) goto LCF9D;
        From(0xCF8F); MuteMusicWhenLoadingBetweenAreas_7D03D(); if (_to != 0xCF8F) return;
        Y = 0x00;
        R[0x707] = Y;
        R[0x709]++;
        A = 0x00;
        _n = _z = A;
    LCF9A:
        At_7CFF8();
        return;
    LCF9D:
        Y = 0x04;
        R[0x5E9] = Y;
        Y = R[0x706];
        _n = _z = Y;
        if (Y != 0) goto LCF9A;
        Y = R[0x561];
        _n = _z = Y;
        if (Y != 0) goto LCF9A;
        R[0x5E9] = Y;
        At_7CFF8();
        return;
    LCFB2:
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        R[0x561] = A;
        A = Pull();
        X = R[0x704];
        if (X != 0) goto LCFC2;
        A &= 0x03;
        R[0x75C] = A;
    LCFC2:
        A &= 0x01;
        R[0x701] = A;
        A = R[0x561];
        C = A >= 0x24;
        _n = _z = (byte)(A - 0x24);
        if (A >= 0x24) { At_7CFEC(); return; }
        A = R[0x75B];
        _n = _z = A;
        if (A == 0) { At_7CFEC(); return; }
        C = false;
        Add(0x04);
        R[0x75C] = A;
        R[0x75B]--;
        _n = _z = R[0x75B];
        if (_z != 0) { At_7CFEC(); return; }
        A = R[0x56B];
        C = A >= 0x07;
        _n = _z = (byte)(A - 0x07);
        if (A == 0x07) { At_7CFEC(); return; }
        From(0xCFE7); MuteMusicWhenLoadingBetweenAreas_7D03D(); if (_to != 0xCFE7) return;
        A = 0x02;
        _n = _z = A;
        if (A != 0) { At_7CFF3(); return; }
        At_7CFEC(); return;
    }

    private void At_7CFEC()
    {
        X = R[0x704];
        _n = _z = X;
        if (X != 0) { At_7CFF6(); return; }
        A = 0x00;
        _n = _z = A;
        At_7CFF3(); return;
    }

    private void At_7CFF3()
    {
        R[0x75F] = A;
        At_7CFF6(); return;
    }

    private void At_7CFF6()
    {
        A = 0x07;
        _n = _z = A;
        At_7CFF8(); return;
    }

    private void At_7CFF8()
    {
        R[0x736] = A;
        Back();
        return;
    }

    private void TakeDoorExit_7CFFC()
    {
        From(0xCFFE); SwapToSavedPRG_7FFC9(); if (_to != 0xCFFE) return;
        A = R[0x561];
        _n = _z = A;
        At_7D002(); return;
    }

    private void At_7D000()
    {
        Add(Read(Word((byte)(0x05 + X))));
        _n = _z = A;
        At_7D002(); return;
    }

    private void At_7D002()
    {
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        AddOnly(R[0x3B]);
        Y = A;
        A = Read(0x8817 + Y);
        A &= 0xFC;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        R[0x561] = A;
        A = Read(0x8817 + Y);
        A &= 0x03;
        R[0x75C] = A;
        A &= 0x01;
        R[0x701] = A;
        A = R[0x75B];
        C = false;
        Add(0x04);
        X = A;
        _n = _z = X;
        From(0xD027); At_7C690(); if (_to != 0xD027) return;
        From(0xD02A); At_7CFEC(); if (_to != 0xD02A) return;
        X = R[0x75B];
        X--;
        _n = _z = X;
        if (X != 0) { At_7D041(); return; }
        A = R[0x56B];
        C = A >= 0x07;
        _n = _z = (byte)(A - 0x07);
        if (A == 0x07) { At_7D041(); return; }
        A = 0x08;
        _n = _z = A;
        R[0x75F] = A;
        MuteMusicWhenLoadingBetweenAreas_7D03D(); return;
    }

    private void MuteMusicWhenLoadingBetweenAreas_7D03D()
    {
        A = 0x80;
        _n = _z = A;
        R[0xEB] = A;
        At_7D041(); return;
    }

    private void At_7D041()
    {
        Back();
        return;
    }

    private void At_7D042()
    {
        A = 0x02;
        _n = _z = A;
        From(0xD046); SwapCHR_7FFB1(); if (_to != 0xD046) return;
        From(0xD049); EraseNameTables0and1SetScrollTo00_7D266(); if (_to != 0xD049) return;
        At_7CF05();
        return;
    }

    private void At_7D04D()
    {
        A = 0x06;
        _n = _z = A;
        From(0xD051); SwapCHR_7FFB1(); if (_to != 0xD051) return;
        From(0xD054);
        JmpToRoutineAtIndex073DInTableAddressFromTheTopO_7D382();
        return;
    }

    private void SetPPUMacroForPalettes_7D05B()
    {
        Y = 0x03;
        A = Read(Word(0xD4) + Y);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A &= 0x30;
        R[0x00] = A;
        A = Read(Word(0xD4) + Y);
        A = (byte)(A << 1);
        A &= 0x70;
        if (A != 0x10) goto LD07D;
        X = R[0x707];
        if (X != 0) goto LD07D;
        X = R[0x785];
        if (X != 0) goto LD07D;
        A = 0x40;
        R[0x00] = A;
        A = (byte)(A << 1);
    LD07D:
        X = A;
        Y = 0x00;
        A = 0x3F;
        R[0x302] = A;
        R[0x303] = Y;
    LD088:
        A = Read(0x7919 + X);
        R[0x305 + Y] = A;
        X++;
        Y++;
        if (Y < 0x10) goto LD088;
        X = R[0x00];
    LD096:
        A = Read(0x79A9 + X);
        if (A != 0xFF) goto LD0A3;
        A = R[0x305];
        R[0x751] = A;
    LD0A3:
        R[0x305 + Y] = A;
        X++;
        Y++;
        C = Y >= 0x20;
        if (Y < 0x20) goto LD096;
        R[0x304] = Y;
        A = 0xFF;
        R[0x305 + Y] = A;
        R[0x73D]++;
        _n = _z = R[0x73D];
        Back();
        return;
    }

    private void At_7D0B8()
    {
        A = 0x03;
        _n = _z = A;
        At_7D11A();
        return;
    }

    private void At_7D0FC()
    {
        From(0xD0FE); SwapToPRG0_7FFC5(); if (_to != 0xD0FE) return;
        A = 0x80;
        R[0x74F] = A;
        R[0x750] = A;
        Y = R[0x301];
        _n = _z = Y;
        From(0xD10C); Go(0x96A8); if (_to != 0xD10C) return;
        A = 0x40;
        R[0x74F] = A;
        Y = R[0x301];
        _n = _z = Y;
        From(0xD117); Go(0x96A8); if (_to != 0xD117) return;
        A = 0x07;
        _n = _z = A;
        At_7D11A(); return;
    }

    private void At_7D11A()
    {
        R[0x73D]++;
        _n = _z = R[0x73D];
        At_7D158();
        return;
    }

    private void At_7D120()
    {
    LD120:
        From(0xD122); SwapToPRG0_7FFC5(); if (_to != 0xD122) return;
        From(0xD125); Go(0x9A04); if (_to != 0xD125) return;
        From(0xD128); SwapToSavedPRG_7FFC9(); if (_to != 0xD128) return;
        X = 0x05;
    LD12B:
        R[0x10] = X;
        A = R[(byte)(0xB6 + X)];
        if (A != 0) goto LD135;
        X = A;
        _n = _z = X;
        From(0xD134); At_7D625(); if (_to != 0xD134) return;
    LD135:
        X--;
        if (X < 0x80) goto LD12B;
        A = R[0x740];
        if (A == 0) goto LD143;
        C = A >= 0x05;
        _n = _z = (byte)(A - 0x05);
        if (A == 0x05) goto LD14B;
        if (A != 0x05) goto LD120;
    LD143:
        R[0x722]--;
        _n = R[0x722];
        if (_n < 0x80) goto LD14B;
        R[0x736]++;
    LD14B:
        A = 0x02;
        _n = _z = A;
        At_7D158();
        return;
    }

    private void At_7D150()
    {
        R[0x736]++;
        A = 0x08;
        _n = _z = A;
        At_7D158();
        return;
    }

    private void At_7D158()
    {
        R[0x725] = A;
        Back();
        return;
    }

    private void At_7D15C()
    {
        A = R[0x738];
        T = R[0x739];
        C = A >= T;
        _n = _z = (byte)(A - T);
        R[0x739] = A;
        if (_z != 0) { At_7D195(); return; }
        Back();
        return;
    }

    private void At_7D168()
    {
        A = R[0x736];
        T = R[0x737];
        C = A >= T;
        _n = _z = (byte)(A - T);
        R[0x737] = A;
        if (_z != 0) { At_7D18D(); return; }
        Back();
        return;
    }

    private void At_7D174()
    {
        A = R[0x76C];
        T = R[0x76D];
        C = A >= T;
        _n = _z = (byte)(A - T);
        R[0x76D] = A;
        if (_z == 0) { At_7D19A(); return; }
        From(0xD181); RemoveAllSprites_7D24C(); if (_to != 0xD181) return;
        A = R[0x76C];
        Y = 0x00;
        _n = _z = Y;
        R[0x73C] = Y;
        R[0x736] = Y;
        At_7D18D(); return;
    }

    private void At_7D18D()
    {
        Y = 0x00;
        _n = _z = Y;
        R[0x73B] = Y;
        R[0x738] = Y;
        At_7D195(); return;
    }

    private void At_7D195()
    {
        Y = 0x00;
        _n = _z = Y;
        R[0x73D] = Y;
        At_7D19A(); return;
    }

    private void At_7D19A()
    {
        Back();
        return;
    }

    private void ApplyGravityMotion_7D19B()
    {
        Y = 0x00;
        A = R[0x57D + X];
        if (A < 0x80) goto LD1A3;
        Y--;
    LD1A3:
        R[0x07] = Y;
        C = false;
        Add(R[(byte)(0x29 + X)]);
        R[(byte)(0x29 + X)] = A;
        A = R[(byte)(0x19 + X)];
        AddOnly(R[0x07]);
        R[(byte)(0x19 + X)] = A;
        A = R[0x3E6 + X];
        C = false;
        Add(R[0x00]);
        R[0x3E6 + X] = A;
        A = R[0x57D + X];
        Add(0x00);
        R[0x57D + X] = A;
        C = A >= R[0x02];
        _n = _z = (byte)(A - R[0x02]);
        if (A != R[0x02]) goto LD1CD;
        R[0x57D + X] = A;
        A = 0x00;
        _n = _z = A;
        R[0x3E6 + X] = A;
    LD1CD:
        Back();
        return;
    }

    private void XYMovementsRoutine_7D1CE()
    {
        A = R[(byte)(0x70 + X)];
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        R[0x01] = A;
        A = R[(byte)(0x70 + X)];
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        if (A < 0x08) goto LD1E2;
        A |= 0xF0;
    LD1E2:
        R[0x00] = A;
        Y = 0x00;
        _n = (byte)(A - 0x00);
        if (_n < 0x80) goto LD1EB;
        Y--;
    LD1EB:
        R[0x02] = Y;
        A = R[0x3D6 + X];
        C = false;
        Add(R[0x01]);
        R[0x3D6 + X] = A;
        A = 0x00;
        _c = (A & 0x80) != 0;
        A = (byte)(A << 1 | (C ? 1 : 0));
        C = _c;
        Push(A);
        _c = (A & 1) != 0;
        A = (byte)(A >> 1 | (C ? 0x80 : 0));
        C = _c;
        A = R[(byte)(0x4D + X)];
        Add(R[0x00]);
        R[(byte)(0x4D + X)] = A;
        A = R[(byte)(0x3B + X)];
        Add(R[0x02]);
        _n = _z = A;
        R[(byte)(0x3B + X)] = A;
        At_7D247();
        return;
    }

    private void At_7D20A()
    {
        A = R[0x57D + X];
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        R[0x01] = A;
        A = R[0x57D + X];
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        if (A < 0x08) goto LD220;
        A |= 0xF0;
    LD220:
        R[0x00] = A;
        Y = 0x00;
        _n = (byte)(A - 0x00);
        if (_n < 0x80) goto LD229;
        Y--;
    LD229:
        R[0x02] = Y;
        A = R[0x3E6 + X];
        C = false;
        Add(R[0x01]);
        R[0x3E6 + X] = A;
        A = 0x00;
        _c = (A & 0x80) != 0;
        A = (byte)(A << 1 | (C ? 1 : 0));
        C = _c;
        Push(A);
        _c = (A & 1) != 0;
        A = (byte)(A >> 1 | (C ? 0x80 : 0));
        C = _c;
        A = R[0x029 + X];
        Add(R[0x00]);
        R[0x029 + X] = A;
        A = R[(byte)(0x19 + X)];
        Add(R[0x02]);
        _n = _z = A;
        R[(byte)(0x19 + X)] = A;
        At_7D247(); return;
    }

    private void At_7D247()
    {
        A = Pull();
        C = false;
        Add(R[0x00]);
        _n = _z = A;
        Back();
        return;
    }

    private void RemoveAllSprites_7D24C()
    {
        Y = 0x00;
        _n = _z = Y;
        if (Y == 0) { At_7D252(); return; }
        RemoveAllSpritesExceptSprite0_7D250(); return;
    }

    private void RemoveAllSpritesExceptSprite0_7D250()
    {
        Y = 0x04;
        _n = _z = Y;
        At_7D252(); return;
    }

    private void At_7D252()
    {
        A = 0xF8;
    LD254:
        R[0x200 + Y] = A;
        Y++;
        Y++;
        Y++;
        Y++;
        _n = _z = Y;
        if (Y != 0) goto LD254;
        Back();
        return;
    }

    private void At_7D25E()
    {
        From(0xD260); At_7D27D(); if (_to != 0xD260) return;
        EraseNameTable1_7D261(); return;
    }

    private void EraseNameTable1_7D261()
    {
        A = 0x24;
        _n = _z = A;
        EraseNameTable0_7D263(); return;
    }

    private void EraseNameTable0_7D263()
    {
        goto LD2BE;
    LD2BE:
        Y = Read(0x2002);
        Y = 0x30;
        Write(0x2000, Y);
        Y = 0x00;
        Write(0x2006, A);
        Write(0x2006, Y);
        X = 0x03;
        A = 0xF4;
    LD2D2:
        Write(0x2007, A);
        Y++;
        if (Y != 0) goto LD2D2;
        X--;
        if (X != 0) goto LD2D2;
    LD2DB:
        Write(0x2007, A);
        Y++;
        C = Y >= 0xC0;
        if (Y != 0xC0) goto LD2DB;
        A = 0x00;
    LD2E5:
        Write(0x2007, A);
        Y++;
        _n = _z = Y;
        if (Y != 0) goto LD2E5;
        At_7D2EB(); return;
    }

    private void EraseNameTables0and1SetScrollTo00_7D266()
    {
        From(0xD268); EraseNameTable1_7D261(); if (_to != 0xD268) return;
        At_7D269(); return;
    }

    private void At_7D269()
    {
        A = 0x20;
        _n = _z = A;
        From(0xD26D); EraseNameTable0_7D263(); if (_to != 0xD26D) return;
        A = 0x00;
        _n = _z = A;
        R[0xFC] = A;
        R[0xFD] = A;
        R[0x746] = A;
        Write(0x2005, A);
        Write(0x2005, A);
        At_7D27D(); return;
    }

    private void At_7D27D()
    {
        R[0x73D]++;
        _n = _z = R[0x73D];
        Back();
        return;
    }

    private void ResetMemoryRanges_7D281()
    {
        X = 0x00;
        A = X;
    LD284:
        Write(0x0700 + X, A);
        X--;
        if (X != 0) goto LD284;
        X = 0x00;
        A = X;
    LD28D:
        R[0x600 + X] = A;
        X--;
        _n = _z = X;
        if (X != 0) goto LD28D;
        At_7D293(); return;
    }

    private void At_7D293()
    {
        X = 0x00;
        A = X;
    LD296:
        R[0x500 + X] = A;
        X--;
        _n = _z = X;
        if (X != 0) goto LD296;
        SetMemory3004FFAnd00DFToZero_7D29C(); return;
    }

    private void SetMemory3004FFAnd00DFToZero_7D29C()
    {
        X = 0x00;
        A = X;
    LD29F:
        R[0x400 + X] = A;
        X--;
        if (X != 0) goto LD29F;
        X = 0x00;
        A = X;
    LD2A8:
        R[0x300 + X] = A;
        X--;
        if (X != 0) goto LD2A8;
        X = 0xDF;
    LD2B0:
        R[(byte)(0x00 + X)] = A;
        X--;
        C = X >= 0xFF;
        _n = _z = (byte)(X - 0xFF);
        if (X != 0xFF) goto LD2B0;
        R[0x302] = X;
        R[0x363] = X;
        Back();
        return;
    }

    private void At_7D2EB()
    {
        Back();
        return;
    }

    private void At_7D2EC() => Round_7D2EC(0);
    private void At_7D323() => Round_7D2EC(1);
    private void Round_7D2EC(int at)
    {
        switch (at)
        {
            case 0: goto LD2EC;
            case 1: goto LD323;
        }
        return;
    LD2EC:
        Y = 0x00;
        A = Read(Word(0x00) + Y);
        C = A >= 0xFF;
        _n = _z = (byte)(A - 0xFF);
        if (A == 0xFF) { At_7D2EB(); return; }
        if (A != 0x4C) goto LD307;
        Y++;
        A = Read(Word(0x00) + Y);
        X = A;
        Y++;
        A = Read(Word(0x00) + Y);
        R[0x01] = A;
        R[0x00] = X;
        Y = 0x00;
        A = Read(Word(0x00) + Y);
    LD307:
        X = Read(0x2002);
        Write(0x2006, A);
        Y++;
        A = Read(Word(0x00) + Y);
        Write(0x2006, A);
        Y++;
        A = Read(Word(0x00) + Y);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Push(A);
        A = R[0xFF];
        A |= 0x04;
        if (C) goto LD320;
        A &= 0xFB;
    LD320:
        Write(0x2000, A);
    LD323:
        A = Pull();
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        if (!C) goto LD32A;
        A |= 0x02;
        Y++;
    LD32A:
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        X = A;
    LD32D:
        if (C) goto LD330;
        Y++;
    LD330:
        A = Read(Word(0x00) + Y);
        Write(0x2007, A);
        X--;
        if (X != 0) goto LD32D;
        Y++;
        A = Y;
        C = false;
        Add(R[0x00]);
        R[0x00] = A;
        if (!C) goto LD2EC;
        R[0x01]++;
        goto LD2EC;
    }

    private void ControllersInput_7D346()
    {
    LD346:
        From(0xD348); ControllersInputCapture_7D367(); if (_to != 0xD348) return;
        A = R[0xF5];
        _n = _z = A;
        R[0x00] = A;
        From(0xD34F); ControllersInputCapture_7D367(); if (_to != 0xD34F) return;
        A = R[0xF5];
        C = A >= R[0x00];
        _n = _z = (byte)(A - R[0x00]);
        if (A != R[0x00]) goto LD346;
        X = 0x01;
    LD358:
        A = R[(byte)(0xF5 + X)];
        Y = A;
        A ^= R[(byte)(0xF7 + X)];
        A &= R[(byte)(0xF5 + X)];
        R[(byte)(0xF5 + X)] = A;
        R[(byte)(0xF7 + X)] = Y;
        X--;
        _n = _z = X;
        if (X < 0x80) goto LD358;
        Back();
        return;
    }

    private void ControllersInputCapture_7D367()
    {
        X = 0x01;
        Write(0x4016, X);
        X--;
        Write(0x4016, X);
        X = 0x08;
    LD372:
        A = Read(0x4016);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        R[0xF5] = (byte)(R[0xF5] << 1 | (C ? 1 : 0));
        A = Read(0x4017);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _c = (R[0xF6] & 0x80) != 0;
        R[0xF6] = (byte)(R[0xF6] << 1 | (C ? 1 : 0));
        C = _c;
        X--;
        _n = _z = X;
        if (X != 0) goto LD372;
        Back();
        return;
    }

    private void JmpToRoutineAtIndex073DInTableAddressFromTheTopO_7D382()
    {
        A = R[0x73D];
        _n = _z = A;
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385(); return;
    }

    private void PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385()
    {
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Y = A;
        A = Pull();
        R[0x0C] = A;
        A = Pull();
        R[0x0D] = A;
        Y++;
        A = Read(Word(0x0C) + Y);
        R[0x0E] = A;
        Y++;
        A = Read(Word(0x0C) + Y);
        _n = _z = A;
        R[0x0F] = A;
        Go(Word(0x0E));
        return;
    }

    private void CheckIfLinkDied0494Linkdeath_7D3CC()
    {
        A = R[0x494];
        _n = _z = A;
        if (A == 0) goto LD3E9;
        X = R[0x50C];
        _n = _z = X;
        if (X != 0) goto LD3E9;
        R[0x494] = X;
        X++;
        R[0xEC] = X;
        A = 0x02;
        R[0x76C] = A;
        A = 0x00;
        _n = _z = A;
        Write(0x2001, A);
        At_7E18A();
        return;
    LD3E9:
        From(0xD3EB); SwapToPRG0_7FFC5(); if (_to != 0xD3EB) return;
        From(0xD3EE); Go(0x8DC3); if (_to != 0xD3EE) return;
        A = R[0x12];
        A &= 0x01;
        X = A;
        A = Read(0x070C + X);
        if (A == 0) goto LD433;
        T = (byte)(Read(0x070C + X) - 1);
        Write(0x070C + X, T);
        A = Read(0x0783 + X);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        C = true;
        SubOnly(0x01);
        R[0x00] = A;
        A = Read(0x0773 + X);
        C = false;
        Add(0x02);
        if (C) goto LD415;
        if (A < R[0x00]) goto LD41C;
    LD415:
        A = 0x00;
        Write(0x070C + X, A);
        A = R[0x00];
    LD41C:
        Write(0x0773 + X, A);
        A = R[0x74F];
        A |= Read(0xD3CA + X);
        R[0x74F] = A;
        A = R[0x7FB];
        if (A == 0x10) goto LD433;
        A = 0x10;
        R[0xEF] = A;
    LD433:
        A = R[0x756];
        A |= R[0x755];
        if (A == 0) goto LD477;
        Y = 0x0A;
        A = R[0x756];
        X = R[0x755];
        if (X != 0) goto LD44B;
        if (A >= 0x0A) goto LD44B;
        Y = 0x01;
    LD44B:
        R[0x00] = Y;
        C = true;
        Sub(R[0x00]);
        R[0x756] = A;
        if (C) goto LD458;
        R[0x755]--;
    LD458:
        A = R[0x776];
        C = false;
        Add(R[0x00]);
        R[0x776] = A;
        A = R[0x775];
        Add(0x00);
        R[0x775] = A;
        A = R[0x7FB];
        if (A == 0x10) goto LD474;
        A = 0x10;
        R[0xEF] = A;
    LD474:
        goto LD4A3;
    LD477:
        A = R[0x5E8];
        if (A == 0) goto LD4AB;
        R[0x5E8]--;
        A = R[0x776];
        A |= R[0x775];
        if (A == 0) goto LD4AB;
        A = R[0x776];
        C = true;
        Sub(0x01);
        R[0x776] = A;
        A = R[0x775];
        Sub(0x00);
        R[0x775] = A;
        A = R[0x7FB];
        if (A == 0x10) goto LD4A3;
        A = 0x10;
        R[0xEF] = A;
    LD4A3:
        A = R[0x74F];
        A |= 0x40;
        R[0x74F] = A;
    LD4AB:
        A = R[0x74C];
        C = A >= 0x02;
        _n = _z = (byte)(A - 0x02);
        if (A >= 0x02) goto LD4CE;
    LD4B2:
        T = Screen.AfterCounters();
        V = (T & 0x40) != 0;
        if (!V) goto LD4B2;
        A = R[0xFF];
        A |= R[0x746];
        R[0xFF] = A;
        X = R[0xFD];
        Y = 0x10;
    LD4C2:
        Y--;
        _n = _z = Y;
        if (Y != 0) goto LD4C2;
        Write(0x2000, A);
        Write(0x2005, X);
        Write(0x2005, Y);
    LD4CE:
        From(0xD4D0); Go(0x968D); if (_to != 0xD4D0) return;
        A = R[0x565];
        C = A >= 0x20;
        _n = _z = (byte)(A - 0x20);
        if (A >= 0x20) goto LD4F3;
        A = R[0x7FB];
        C = A >= 0x10;
        _n = _z = (byte)(A - 0x10);
        if (A >= 0x10) goto LD4F3;
        A = R[0x7FC];
        C = A >= 0x40;
        _n = _z = (byte)(A - 0x40);
        if (A == 0x40) goto LD4F3;
        A = R[0x7FE];
        C = A >= 0x02;
        _n = _z = (byte)(A - 0x02);
        if (A == 0x02) goto LD4F3;
        A = R[0xEF];
        A |= 0x40;
        _n = _z = A;
        R[0xEF] = A;
    LD4F3:
        From(0xD4F5); Go(0x903A); if (_to != 0xD4F5) return;
        A = 0x00;
        _n = _z = A;
        R[0x754] = A;
        R[0x5E7] = A;
        From(0xD500); Go(0x9925); if (_to != 0xD500) return;
        From(0xD503); SwapToSavedPRG_7FFC9(); if (_to != 0xD503) return;
        From(0xD506); At_7D5A7(); if (_to != 0xD506) return;
        From(0xD509); SwapToPRG0_7FFC5(); if (_to != 0xD509) return;
        From(0xD50C); Go(0x80E5); if (_to != 0xD50C) return;
        From(0xD50F); Go(0x9847); if (_to != 0xD50F) return;
        From(0xD512); Go(0xA6D2); if (_to != 0xD512) return;
        A = R[0x497];
        if (A == 0) goto LD51F;
        R[0x497]--;
        A = 0x06;
        R[0x80] = A;
    LD51F:
        A = R[0x518];
        _n = _z = A;
        if (A == 0) goto LD52D;
        C = A >= 0x03;
        _n = _z = (byte)(A - 0x03);
        if (A >= 0x03) goto LD52D;
        A = R[0x12];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _n = _z = A;
        if (C) goto LD538;
    LD52D:
        From(0xD52F); LinksDisplayRoutine_7EBF0(); if (_to != 0xD52F) return;
        A = R[0x503];
        _n = _z = A;
        if (A != 0) goto LD538;
        From(0xD537); RelatedToBreakableBlock_7E1DD(); if (_to != 0xD537) return;
    LD538:
        A = R[0x736];
        C = A >= 0x0B;
        _n = _z = (byte)(A - 0x0B);
        if (A != 0x0B) goto LD545;
        R[0x727]++;
        R[0x729]++;
        _n = _z = R[0x729];
    LD545:
        Go(0x99E6);
        return;
    }

    private void At_7D55E()
    {
        A &= 0x08;
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        Add(0x78);
        R[0x201 + Y] = A;
        A = 0x01;
        _n = _z = A;
        R[0x202 + Y] = A;
        At_7D56C(); return;
    }

    private void At_7D56C()
    {
        Back();
        return;
    }

    private void At_7D56D()
    {
        goto LD56D;
    LD548:
        Y = R[(byte)(0x97 + X)];
        A = R[0xCA];
        A &= 0x08;
        if (A != 0) goto LD55A;
        A = R[(byte)(0x30 + X)];
        R[0x200 + Y] = A;
        A = R[0xCE];
        R[0x203 + Y] = A;
    LD55A:
        R[(byte)(0x87 + X)]++;
        A = R[(byte)(0x87 + X)];
        _n = _z = A;
        At_7D55E(); return;
    LD56D:
        A = X;
        C = false;
        Add(0x07);
        X = A;
        Y = 0x02;
        _n = _z = Y;
        From(0xD576); At_7F27D(); if (_to != 0xD576) return;
        X = R[0x10];
        A = R[(byte)(0x87 + X)];
        _n = _z = A;
        if (A == 0) { At_7D56C(); return; }
        if (A >= 0x80) goto LD548;
        C = true;
        Sub(0x01);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Y = A;
        A = Read(0x6D00 + Y);
        R[0x0E] = A;
        A = Read(0x6D01 + Y);
        _n = _z = A;
        JUMPSTOE_7D6D6();
        return;
    }

    private void At_7D5A7()
    {
        A = R[0xB5];
        _n = _z = A;
        if (A == 0) goto LD5D9;
        R[0x485]++;
        X = 0x05;
    LD5B0:
        R[0x10] = X;
        A = R[0x485];
        if (A < 0x06) goto LD5BE;
        A = 0x00;
        R[0x485] = A;
    LD5BE:
        C = false;
        Add(R[0x10]);
        Y = A;
        A = Read(0xD58F + Y);
        R[(byte)(0x91 + X)] = A;
        A = Read(0xD59B + Y);
        _n = _z = A;
        R[(byte)(0x97 + X)] = A;
        From(0xD5CE); At_7D5DA(); if (_to != 0xD5CE) return;
        X = R[0x10];
        _n = _z = X;
        From(0xD5D3); At_7D56D(); if (_to != 0xD5D3) return;
        X = R[0x10];
        X--;
        _n = _z = X;
        if (X < 0x80) goto LD5B0;
    LD5D9:
        Back();
        return;
    }

    private void At_7D5DA()
    {
        Y = 0x01;
        X++;
        _n = _z = X;
        From(0xD5DF); At_7F27D(); if (_to != 0xD5DF) return;
        X = R[0x10];
        A = R[(byte)(0xB6 + X)];
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Y = A;
        A = Read(0xD5F1 + Y);
        R[0x0E] = A;
        A = Read(0xD5F2 + Y);
        _n = _z = A;
        JUMPSTOE_7D6D6();
        return;
    }

    private void At_7D603()
    {
        A = R[0x759];
        _n = _z = A;
        if (A != 0) { At_7D624(); return; }
        A = R[0x71F];
        A = (byte)(A >> 1);
        A ^= 0x01;
        X = A;
        A = R[0x732];
        T = R[0x733];
        C = A >= T;
        _n = _z = (byte)(A - T);
        if (!C) { At_7D625(); return; }
        if (A == 0x02) goto LD620;
        C = X >= 0x01;
        _n = _z = (byte)(X - 0x01);
        if (X == 0x01) { At_7D625(); return; }
        Back();
        return;
    LD620:
        C = X >= 0x00;
        _n = _z = (byte)(X - 0x00);
        if (X == 0x00) { At_7D625(); return; }
        At_7D624(); return;
    }

    private void At_7D624()
    {
        Back();
        return;
    }

    private void At_7D625()
    {
        A = Read(0x0732 + X);
        R[0x00] = A;
        A = Read(0x0734 + X);
        R[0x01] = A;
        X = R[0x10];
        Y = 0x01;
    LD633:
        A = Y;
        Y = 0x00;
        T = Read(Word(0xD6) + Y);
        C = A >= T;
        _n = _z = (byte)(A - T);
        if (C) { At_7D624(); return; }
        Y = A;
        Y++;
        A = Read(Word(0xD6) + Y);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        _c = (A & 0x80) != 0;
        A = (byte)(A << 1 | (C ? 1 : 0));
        C = _c;
        A = (byte)(A << 1 | (C ? 1 : 0));
        A &= 0x03;
        if (A == R[0x00]) goto LD64B;
    LD647:
        Y++;
        goto LD633;
    LD64B:
        Y--;
        A = Read(Word(0xD6) + Y);
        A &= 0x0F;
        if (A == R[0x01]) goto LD658;
        Y++;
        goto LD647;
    LD658:
        A = Read(Word(0xD6) + Y);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        _n = _z = A;
        if (C) { At_7D6C0(); return; }
        R[(byte)(0xB6 + X)]++;
        Push(A);
        C = true;
        A = (byte)(A >> 1 | (C ? 0x80 : 0));
        Write(Word(0xD6) + Y, A);
        R[0x02] = Y;
        A = Pull();
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A &= 0x07;
        Y = A;
        A = Read(0xD5FB + Y);
        R[(byte)(0x2A + X)] = A;
        Y = R[0x02];
        R[(byte)(0xBC + X)] = Y;
        A = R[0x00];
        R[(byte)(0x3C + X)] = A;
        A = R[0x01];
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        R[(byte)(0x4E + X)] = A;
        Y++;
        A = Read(Word(0xD6) + Y);
        A &= 0x3F;
        _n = _z = A;
        R[(byte)(0xA1 + X)] = A;
        From(0xD68D); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xD68D) return;
        A = Read(0xD5F9 + Y);
        R[(byte)(0x71 + X)] = A;
        A = 0x01;
        R[(byte)(0x1A + X)] = A;
        A = (byte)(A >> 1);
        R[0x40E + X] = A;
        R[(byte)(0xAF + X)] = A;
        R[(byte)(0x81 + X)] = A;
        R[0x43E + X] = A;
        R[0x57E + X] = A;
        R[0x444 + X] = A;
        R[0x4A0 + X] = A;
        Y = R[(byte)(0xA1 + X)];
        A = Read(0x6D21 + Y);
        R[(byte)(0xC2 + X)] = A;
        A = Y;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Y = A;
        A = Read(0x6D45 + Y);
        R[0x0E] = A;
        A = Read(0x6D46 + Y);
        _n = _z = A;
        JUMPSTOE_7D6D6();
        return;
    }

    private void At_7D6C0()
    {
        Back();
        return;
    }

    private void LinkCollisionDetection_7D6C1()
    {
        A = R[(byte)(0xA8 + X)];
        A &= 0x10;
        _n = _z = A;
        if (A == 0) { At_7D6C0(); return; }
        LinkHitRoutine_7E2EF();
        return;
    }

    private void EnemyEveryFrameRoutine_7D6CA()
    {
        A = R[(byte)(0xA1 + X)];
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Y = A;
        A = Read(0x6D8D + Y);
        R[0x0E] = A;
        A = Read(0x6D8E + Y);
        _n = _z = A;
        JUMPSTOE_7D6D6(); return;
    }

    private void JUMPSTOE_7D6D6()
    {
        R[0x0F] = A;
        Go(Word(0x0E));
        return;
    }

    private void EnemyRoutines1Deeler_7D6DF()
    {
        From(0xD6E1); EnemyStopsWhenHit_7DA02(); if (_to != 0xD6E1) return;
        From(0xD6E4); LinkCollisionDetection_7D6C1(); if (_to != 0xD6E4) return;
        A = R[(byte)(0xAF + X)];
        _n = _z = A;
        if (A < 0x80) goto LD6EC;
        goto LD750;
    LD6EC:
        From(0xD6EE); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xD6EE) return;
        A = R[(byte)(0xAF + X)];
        if (A != 0) goto LD711;
        A = R[0x0F];
        Add(0x40);
        C = A >= 0x80;
        if (A < 0x80) goto LD706;
    LD6FB:
        A = Read(0xD6DD + Y);
        _n = _z = A;
        R[(byte)(0x71 + X)] = A;
        From(0xD702); SimpleHorizontalMovement_7DEB8(); if (_to != 0xD702) return;
        goto LD74D;
    LD706:
        A = R[0x51B + X];
        A &= 0x1F;
        A |= R[0xC9];
        if (A != 0) goto LD6FB;
    LD70F:
        R[(byte)(0xAF + X)]++;
    LD711:
        A = R[(byte)(0xAF + X)];
        A = (byte)(A >> 1);
        Y = A;
        A = R[(byte)(0x2A + X)];
        if (A != R[0x5DC + Y]) goto LD728;
        A = R[(byte)(0xAF + X)];
        C = A >= 0x02;
        if (A != 0x02) goto LD70F;
        A = 0x00;
        _n = _z = A;
        R[(byte)(0xAF + X)] = A;
        if (_z == 0) goto LD74D;
    LD728:
        A = R[(byte)(0xA1 + X)];
        C = A >= 0x0E;
        if (A != 0x0E) goto LD744;
        A = R[(byte)(0x2A + X)];
        C = A >= 0x8E;
        if (A < 0x8E) goto LD744;
        _c = (R[(byte)(0xAF + X)] & 1) != 0;
        R[(byte)(0xAF + X)] = (byte)(R[(byte)(0xAF + X)] >> 1 | (C ? 0x80 : 0));
        C = _c;
        A = 0x00;
        R[(byte)(0x71 + X)] = A;
        A = 0x20;
        _n = _z = A;
        R[0x57E + X] = A;
        R[0x504 + X] = A;
        if (_z != 0) goto LD773;
    LD744:
        A = Read(0xD6DB + Y);
        _n = _z = A;
        R[0x57E + X] = A;
        From(0xD74C); SimpleVerticalMovement_7DEC8(); if (_to != 0xD74C) return;
    LD74D:
        At_7DE40();
        return;
    LD750:
        A = R[0x504 + X];
        _n = _z = A;
        if (A != 0) goto LD773;
        A = R[0x51B + X];
        A &= 0x3F;
        A |= 0x40;
        _n = _z = A;
        R[0x504 + X] = A;
        From(0xD761); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xD761) return;
        A = Read(0xD6DD + Y);
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        R[(byte)(0x71 + X)] = A;
        A = R[0x51B + X];
        A &= 0x07;
        A |= 0xE8;
        _n = _z = A;
        R[0x57E + X] = A;
    LD773:
        From(0xD775); SimpleHorizontalMovement_7DEB8(); if (_to != 0xD775) return;
        From(0xD778); SimpleVerticalMovement_7DEC8(); if (_to != 0xD778) return;
        R[0x57E + X]++;
        _n = _z = R[0x57E + X];
        From(0xD77E); At_7DE3D(); if (_to != 0xD77E) return;
        A = R[(byte)(0xA8 + X)];
        A &= 0x04;
        _n = _z = A;
        if (A == 0) goto LD78A;
        From(0xD787); FloorYPosition_7DAC1(); if (_to != 0xD787) return;
        R[(byte)(0x71 + X)] = A;
    LD78A:
        Back();
        return;
    }

    private void EnemyRoutines1BagoBagoGenerator_7D78F()
    {
        A = R[0x12];
        A &= 0x7F;
        if (A != 0) goto LD79E;
        X = 0x05;
    LD797:
        A = R[(byte)(0xB6 + X)];
        if (A == 0) goto LD7A1;
        X--;
        if (X < 0x80) goto LD797;
    LD79E:
        X = R[0x10];
        _n = _z = X;
        Back();
        return;
    LD7A1:
        A = 0x01;
        R[(byte)(0xB6 + X)] = A;
        A = 0x10;
        R[(byte)(0xA1 + X)] = A;
        A = R[0x51B + X];
        A &= 0x01;
        Y = A;
        A = R[0x72C];
        Add(Read(0xD78B + Y));
        R[(byte)(0x4E + X)] = A;
        A = R[0x72A];
        Add(0x00);
        R[(byte)(0x3C + X)] = A;
        A = Read(0xD78D + Y);
        R[(byte)(0x71 + X)] = A;
        A = 0xD0;
        R[(byte)(0x2A + X)] = A;
        R[(byte)(0xBC + X)] = A;
        A = 0xC0;
        R[0x57E + X] = A;
        A = 0x03;
        R[(byte)(0xC2 + X)] = A;
        A = (byte)(A >> 1);
        R[(byte)(0x1A + X)] = A;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        R[0x40E + X] = A;
        Y++;
        R[(byte)(0x60 + X)] = Y;
        X = R[0x10];
        _n = _z = X;
        Back();
        return;
    }

    private void EnemyRoutines1BagoBago0_7D7E1()
    {
        From(0xD7E3); EnemyStopsWhenHit_7DA02(); if (_to != 0xD7E3) return;
        A = R[0xC9];
        A &= 0x0C;
        C = A >= 0x0C;
        _n = _z = (byte)(A - 0x0C);
        if (A != 0x0C) goto LD7F1;
        A = 0x00;
        _n = _z = A;
        R[(byte)(0xB6 + X)] = A;
        Back();
        return;
    LD7F1:
        From(0xD7F3); LinkCollisionDetection_7D6C1(); if (_to != 0xD7F3) return;
        A = R[(byte)(0xAF + X)];
        _n = _z = A;
        if (A != 0) { BagoBagoAndOctorok_7D838(); return; }
        A = R[(byte)(0xA8 + X)];
        A &= 0x04;
        _n = _z = A;
        if (A == 0) { At_7D812(); return; }
        A = R[0x57E + X];
        _n = _z = A;
        if (A >= 0x80) { At_7D812(); return; }
        R[(byte)(0xAF + X)]++;
        _n = _z = R[(byte)(0xAF + X)];
        From(0xD807); FloorYPosition_7DAC1(); if (_to != 0xD807) return;
        At_7D808(); return;
    }

    private void At_7D808()
    {
        From(0xD80A); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xD80A) return;
        A = Read(0xD7DF + Y);
        _n = _z = A;
        R[(byte)(0x71 + X)] = A;
        if (_z != 0) { BagoBagoAndOctorok_7D838(); return; }
        At_7D812(); return;
    }

    private void At_7D812()
    {
        R[0x57E + X]++;
        _n = _z = R[0x57E + X];
        From(0xD817); SimpleVerticalMovement_7DEC8(); if (_to != 0xD817) return;
        At_7D818(); return;
    }

    private void At_7D818()
    {
        A = R[0x504 + X];
        _n = _z = A;
        if (A != 0) goto LD832;
        A = R[(byte)(0x2A + X)];
        Sub(R[0x29]);
        C = A >= 0x11;
        _n = _z = (byte)(A - 0x11);
        if (A >= 0x11) goto LD832;
        A = 0x70;
        R[0x504 + X] = A;
        A = R[0x51B + X];
        _n = _z = A;
        if (A >= 0x80) goto LD832;
        From(0xD831); ShootRock_7D86C(); if (_to != 0xD831) return;
    LD832:
        From(0xD834); SimpleHorizontalMovement_7DEB8(); if (_to != 0xD834) return;
        At_7DE3D();
        return;
    }

    private void BagoBagoAndOctorok_7D838()
    {
        A = R[(byte)(0xA8 + X)];
        A &= 0x04;
        _n = _z = A;
        if (A != 0) goto LD840;
        R[(byte)(0xAF + X)] = A;
    LD840:
        if (_n < 0x80) { At_7D818(); return; }
        EnemyRoutines1BagoBago1_7D842(); return;
    }

    private void EnemyRoutines1BagoBago1_7D842()
    {
        From(0xD844); EnemyStopsWhenHit_7DA02(); if (_to != 0xD844) return;
        From(0xD847); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xD847) return;
        At_7D848(); return;
    }

    private void At_7D848()
    {
        R[(byte)(0xAF + X)]++;
        A = R[(byte)(0xAF + X)];
        A &= 0x7F;
        _n = _z = A;
        if (A != 0) goto LD855;
        A = 0xE0;
        _n = _z = A;
        R[0x57E + X] = A;
    LD855:
        From(0xD857); Gravity_7DEBE(); if (_to != 0xD857) return;
        From(0xD85A); At_7DE3D(); if (_to != 0xD85A) return;
        From(0xD85D); LinkCollisionDetection_7D6C1(); if (_to != 0xD85D) return;
        A = R[(byte)(0xA8 + X)];
        A &= 0x04;
        _n = _z = A;
        if (A == 0) goto LD867;
        FloorYPosition_7DAC1();
        return;
    LD867:
        A = R[0x57E + X];
        _n = _z = A;
        if (A != 0) { At_7D885(); return; }
        ShootRock_7D86C(); return;
    }

    private void ShootRock_7D86C()
    {
        A = R[(byte)(0x60 + X)];
        _n = _z = A;
        Push(A);
        From(0xD871); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xD871) return;
        A = Pull();
        R[(byte)(0x60 + X)] = A;
        Y++;
        A = Y;
        C = A >= R[(byte)(0x60 + X)];
        _n = _z = (byte)(A - R[(byte)(0x60 + X)]);
        if (A != R[(byte)(0x60 + X)]) { At_7D885(); return; }
        From(0xD87D); SpawnNewProjectile_7DBCE(); if (_to != 0xD87D) return;
        if (C) { At_7D885(); return; }
        A = 0x03;
        _n = _z = A;
        R[0x087 + Y] = A;
        At_7D885(); return;
    }

    private void At_7D885()
    {
        Back();
        return;
    }

    private void EnemyRoutines1Octorok_7D888()
    {
        From(0xD88A); EnemyStopsWhenHit_7DA02(); if (_to != 0xD88A) return;
        From(0xD88D); At_7D848(); if (_to != 0xD88D) return;
        A = R[(byte)(0xA8 + X)];
        A &= 0x03;
        _n = _z = A;
        if (A == 0) goto LD897;
        From(0xD896); ChangeEnemyFacingDirectionAndXVelocity_7E8EB(); if (_to != 0xD896) return;
    LD897:
        From(0xD899); SimpleHorizontalMovement_7DEB8(); if (_to != 0xD899) return;
        A = R[(byte)(0xAF + X)];
        A = (byte)(A << 1);
        C = A >= 0x80;
        _n = _z = (byte)(A - 0x80);
        if (A != 0x80) goto LD8A9;
        From(0xD8A3); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xD8A3) return;
        A = Read(0xD886 + Y);
        R[(byte)(0x71 + X)] = A;
    LD8A9:
        A = R[0x504 + X];
        _n = _z = A;
        if (A != 0) goto LD8BE;
        A = R[0x51B + X];
        A &= 0x7F;
        A |= 0x80;
        R[0x504 + X] = A;
        A = R[(byte)(0xA8 + X)];
        A &= 0x04;
        _n = _z = A;
        if (A != 0) { ShootRock_7D86C(); return; }
    LD8BE:
        Back();
        return;
    }

    private void EnemyRoutines1Elevator_7D8C2()
    {
        A = R[(byte)(0xA8 + X)];
        A &= 0x10;
        _n = _z = A;
        if (A == 0) goto LD91B;
        R[0x754] = A;
        A = 0x00;
        R[0x479] = A;
        R[0x57D] = A;
        A = R[0x743];
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        Y = A;
        A = Read(0xD8BF + Y);
        R[0x57E + X] = A;
        A = R[0x743];
        if (A == 0) goto LD8F4;
        A = R[0xA7];
        A &= 0x0C;
        A ^= R[0x743];
        if (A == 0) goto LD8FB;
        A = 0x20;
        _n = _z = A;
        R[0xEF] = A;
        From(0xD8F3); SimpleVerticalMovement_7DEC8(); if (_to != 0xD8F3) return;
    LD8F4:
        A = R[(byte)(0x2A + X)];
        C = false;
        Add(0x08);
        R[0x29] = A;
    LD8FB:
        A = R[(byte)(0x2A + X)];
        C = A >= 0xD8;
        _n = _z = (byte)(A - 0xD8);
        if (A < 0xD8) goto LD91B;
        A = 0x70;
        R[0x4D] = A;
        A = 0x06;
        R[0x735] = A;
        A = 0x0B;
        R[0x734] = A;
        A = 0x00;
        R[0xFD] = A;
        R[0x72C] = A;
        A = 0x13;
        _n = _z = A;
        At_7E187();
        return;
    LD91B:
        At_7DE40();
        return;
    }

    private void EnemyRoutines1Fairy_7D91E()
    {
        A = R[0xC9];
        A &= 0x08;
        _n = _z = A;
        if (A != 0) goto LD931;
        A = R[(byte)(0x81 + X)];
        A |= R[0x7FE];
        _n = _z = A;
        if (A != 0) goto LD931;
        A = 0xC0;
        R[0xEC] = A;
        R[(byte)(0x81 + X)]++;
        _n = _z = R[(byte)(0x81 + X)];
    LD931:
        From(0xD933); At_7DE40(); if (_to != 0xD933) return;
        Y = R[(byte)(0xAF + X)];
        if (Y != 0) goto LD947;
        A = R[(byte)(0xA8 + X)];
        A &= 0x10;
        _n = _z = A;
        if (A == 0) goto LD946;
        R[(byte)(0xAF + X)]++;
        R[0xDE]++;
        Y--;
        _n = _z = Y;
        R[0x70D] = Y;
    LD946:
        Back();
        return;
    LD947:
        A = R[0x74B];
        A |= 0x10;
        R[0x74B] = A;
        A = R[0x70D];
        _n = _z = A;
        if (A != 0) goto LD946;
        R[0xDE] = A;
        RemoveEnemyOrItem_7DD47();
        return;
    }

    private void EnemyRoutines1RedJar_7D959()
    {
        From(0xD95B); At_7DE3D(); if (_to != 0xD95B) return;
        A = R[(byte)(0xA8 + X)];
        A &= 0x04;
        if (A == 0) goto LD98B;
        A = R[(byte)(0x2A + X)];
        A &= 0xF0;
        R[(byte)(0x2A + X)] = A;
        A = R[(byte)(0xAF + X)];
        A &= 0x7F;
        Y = A;
        A = 0xFF;
        if (Y < 0x0A) goto LD977;
        C = Y >= 0x0E;
        if (Y < 0x0E) goto LD988;
    LD977:
        Y = R[0x57E + X];
        C = Y >= 0x0E;
        if (Y < 0x0E) goto LD988;
        R[(byte)(0x2A + X)]--;
        A = 0xF7;
        C = Y >= 0x30;
        if (Y < 0x30) goto LD988;
        A = 0xF0;
    LD988:
        R[0x57E + X] = A;
    LD98B:
        R[0x57E + X]++;
        _n = _z = R[0x57E + X];
        SimpleVerticalMovement_7DEC8();
        return;
    }

    private void EnemyRoutines1LockedDoor_7D991()
    {
        From(0xD993); At_7DE40(); if (_to != 0xD993) return;
        Y = R[(byte)(0xAF + X)];
        if (Y == 0) goto LD9BA;
        R[(byte)(0xAF + X)]++;
        C = Y >= 0x11;
        _n = _z = (byte)(Y - 0x11);
        if (Y != 0x11) { At_7D9FD(); return; }
        A = 0xF0;
        R[0x87] = A;
        A = R[(byte)(0x4E + X)];
        R[0x54] = A;
        A = R[(byte)(0x3C + X)];
        R[0x42] = A;
        A = 0xAC;
        R[0x30] = A;
        A = 0x01;
        R[0x20] = A;
        R[0xEF] = A;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _n = _z = A;
        R[0xDE] = A;
        RemoveEnemyOrItem_7DD47();
        return;
    LD9BA:
        A = R[(byte)(0xA8 + X)];
        A &= 0x10;
        _n = _z = A;
        R[0x5E7] = A;
        if (_z == 0) { At_7D9FD(); return; }
        A = R[0x13];
        _n = _z = A;
        if (A != 0) goto LD9D0;
        A = 0x00;
        _n = _z = A;
        R[0x05] = A;
        R[0x0B] = A;
        From(0xD9CF); At_7E371(); if (_to != 0xD9CF) return;
    LD9D0:
        From(0xD9D2); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xD9D2) return;
        Y++;
        A = Y;
        A ^= 0x03;
        R[0x5E7] = A;
        A = R[0x78C];
        if (A != 0) goto LD9E7;
        A = R[0x793];
        _n = _z = A;
        if (A == 0) { At_7D9FD(); return; }
        if (!Help.EndlessKeys) R[0x793]--;
    LD9E7:
        A = R[(byte)(0x3C + X)];
        X = A;
        _n = _z = X;
        From(0xD9EC); SetItemRAMBitTo0Bits03_7C295(); if (_to != 0xD9EC) return;
        X = R[0x10];
        A = 0x80;
        R[0xEC] = A;
        R[0xDE] = A;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        R[0x70] = A;
        R[0x57D] = A;
        R[(byte)(0xAF + X)]++;
        _n = _z = R[(byte)(0xAF + X)];
        At_7D9FD(); return;
    }

    private void At_7D9FD()
    {
        Back();
        return;
    }

    private void EnemyStopsWhenHit_7DA02()
    {
        A = R[0x40E + X];
        _n = _z = A;
        if (A == 0) { At_7D9FD(); return; }
        A = Pull();
        A = Pull();
        _n = _z = A;
        At_7DE40();
        return;
    }

    private void EnemyRoutines1Bot_7DA0C()
    {
        From(0xDA0E); EnemyStopsWhenHit_7DA02(); if (_to != 0xDA0E) return;
        A = R[(byte)(0xA8 + X)];
        A &= 0x04;
        _n = _z = A;
        if (A == 0) goto LDA28;
        A = R[0x51B + X];
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        _n = _z = A;
        if (A != 0) goto LDA28;
        A = 0xE5;
        _n = _z = A;
        R[0x57E + X] = A;
        From(0xDA22); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xDA22) return;
        A = Read(0xD9FE + Y);
        _n = _z = A;
        R[(byte)(0x71 + X)] = A;
    LDA28:
        EnemyRoutines1Myu_7DA47();
        return;
    }

    private void EnemyRoutines1Bit_7DA2B()
    {
        From(0xDA2D); EnemyStopsWhenHit_7DA02(); if (_to != 0xDA2D) return;
        A = X;
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A |= R[0x12];
        C = A >= 0xC0;
        _n = _z = (byte)(A - 0xC0);
        if (A < 0xC0) { EnemyRoutines1Myu_7DA47(); return; }
        A = 0x40;
        R[0x5DA] = A;
        A = 0xC0;
        _n = _z = A;
        R[0x5DB] = A;
        At_7DA54();
        return;
    }

    private void EnemyRoutines1Myu_7DA47()
    {
        From(0xDA49); EnemyStopsWhenHit_7DA02(); if (_to != 0xDA49) return;
        A = 0x20;
        R[0x5DA] = A;
        A = 0xE0;
        _n = _z = A;
        R[0x5DB] = A;
        At_7DA54(); return;
    }

    private void At_7DA54()
    {
        From(0xDA56); Gravity_7DEBE(); if (_to != 0xDA56) return;
        From(0xDA59); At_7DE3D(); if (_to != 0xDA59) return;
        From(0xDA5C); LinkCollisionDetection_7D6C1(); if (_to != 0xDA5C) return;
        A = R[(byte)(0x2A + X)];
        C = A >= 0x60;
        if (A < 0x60) goto LDA69;
        A = R[(byte)(0xA8 + X)];
        A &= 0x04;
        _n = _z = A;
        if (A != 0) goto LDA72;
    LDA69:
        A = R[(byte)(0xA8 + X)];
        A &= 0x03;
        _n = _z = A;
        if (A != 0) goto LDAC0;
        SimpleHorizontalMovement_7DEB8();
        return;
    LDA72:
        From(0xDA74); FloorYPosition_7DAC1(); if (_to != 0xDA74) return;
        A = R[(byte)(0xAF + X)];
        _z = A;
        if (A == 0) goto LDA7D;
        R[(byte)(0x81 + X)] = A;
        if (_z != 0) goto LDAA4;
    LDA7D:
        A = R[0x444 + X];
        Push(A);
        A &= 0x0C;
        R[(byte)(0x81 + X)] = A;
        R[0x444 + X]++;
        A = Pull();
        A &= 0x0F;
        C = A >= 0x0F;
        if (A == 0x0F) goto LDA93;
        C = A >= 0x03;
        if (A != 0x03) goto LDAA4;
    LDA93:
        Y = R[0x401 + X];
        A = R[0x5DA + Y];
        R[(byte)(0x71 + X)] = A;
        A = R[(byte)(0xA8 + X)];
        A &= 0x03;
        _n = _z = A;
        if (A != 0) goto LDAA4;
        From(0xDAA3); SimpleHorizontalMovement_7DEB8(); if (_to != 0xDAA3) return;
    LDAA4:
        A = R[0x504 + X];
        _n = _z = A;
        if (A != 0) goto LDAC0;
        A = R[(byte)(0xAF + X)];
        A ^= 0x01;
        R[(byte)(0xAF + X)] = A;
        Y = A;
        A = R[0x51B + X];
        A &= 0x3F;
        A |= Read(0xDA00 + Y);
        R[0x504 + X] = A;
        A &= 0x01;
        _n = _z = A;
        R[0x401 + X] = A;
    LDAC0:
        Back();
        return;
    }

    private void FloorYPosition_7DAC1()
    {
        A = R[(byte)(0x2A + X)];
        A &= 0xF0;
        _n = _z = A;
        R[(byte)(0x2A + X)] = A;
        At_7DAC7(); return;
    }

    private void At_7DAC7()
    {
        A = 0x00;
        _n = _z = A;
        R[0x57E + X] = A;
        Back();
        return;
    }

    private void EnemyRoutines1Moa_7DACF()
    {
        From(0xDAD1); EnemyStopsWhenHit_7DA02(); if (_to != 0xDAD1) return;
        From(0xDAD4); At_7DE54(); if (_to != 0xDAD4) return;
        A = R[0x706];
        C = A >= 0x02;
        _n = _z = (byte)(A - 0x02);
        if (A != 0x02) goto LDAE1;
        A = R[0x78A];
        _n = _z = A;
        if (A == 0) goto LDAE4;
    LDAE1:
        From(0xDAE3); Display_7EF11(); if (_to != 0xDAE3) return;
    LDAE4:
        From(0xDAE6); LinkCollisionDetection_7D6C1(); if (_to != 0xDAE6) return;
        From(0xDAE9); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xDAE9) return;
        A = R[(byte)(0x71 + X)];
        Push(A);
        Add(R[0x70]);
        Add(Read(0xDACD + Y));
        _n = _z = A;
        R[(byte)(0x71 + X)] = A;
        From(0xDAF6); SimpleHorizontalMovement_7DEB8(); if (_to != 0xDAF6) return;
        A = Pull();
        R[(byte)(0x71 + X)] = A;
        Y = 0x02;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        if (C) goto LDB00;
        Y--;
    LDB00:
        R[(byte)(0x60 + X)] = Y;
        A = R[(byte)(0xAF + X)];
        _n = _z = A;
        if (A != 0) goto LDB2D;
        A = R[0x504 + X];
        _n = _z = A;
        if (A != 0) goto LDB2C;
        R[(byte)(0xAF + X)]++;
        A = R[0x51B + X];
        A &= 0x01;
        Y = A;
        A = R[(byte)(0x2A + X)];
        if (A >= 0x40) goto LDB1B;
        Y = 0x00;
    LDB1B:
        C = A >= 0xC0;
        if (A < 0xC0) goto LDB21;
        Y = 0x01;
    LDB21:
        A = Read(0xDACD + Y);
        R[0x57E + X] = A;
        A = R[(byte)(0x60 + X)];
        _n = _z = A;
        R[0x401 + X] = A;
    LDB2C:
        Back();
        return;
    LDB2D:
        From(0xDB2F); SimpleVerticalMovement_7DEC8(); if (_to != 0xDB2F) return;
        Y = R[0x401 + X];
        Y--;
        if (Y == 0) goto LDB3F;
        R[(byte)(0x71 + X)]++;
        A = R[(byte)(0x71 + X)];
        C = A >= 0x20;
        _n = _z = (byte)(A - 0x20);
        if (A == 0x20) goto LDB47;
        Back();
        return;
    LDB3F:
        R[(byte)(0x71 + X)]--;
        A = R[(byte)(0x71 + X)];
        C = A >= 0xE0;
        _n = _z = (byte)(A - 0xE0);
        if (A != 0xE0) goto LDB4E;
    LDB47:
        R[(byte)(0xAF + X)]--;
        A = 0x20;
        _n = _z = A;
        R[0x504 + X] = A;
    LDB4E:
        Back();
        return;
    }

    private void EnemyRoutines1AcheAndAcheman_7DB53()
    {
        From(0xDB55); EnemyStopsWhenHit_7DA02(); if (_to != 0xDB55) return;
        A = R[(byte)(0xA1 + X)];
        C = A >= 0x0A;
        if (A != 0x0A) goto LDB79;
        A = R[(byte)(0xAF + X)];
        if (A == 0) goto LDB79;
        R[(byte)(0xAF + X)]--;
        C = A >= 0x18;
        _n = _z = (byte)(A - 0x18);
        if (A != 0x18) goto LDB73;
        From(0xDB68); SpawnNewProjectile_7DBCE(); if (_to != 0xDB68) return;
        if (C) goto LDB73;
        A = R[0x030 + Y];
        Add(0x02);
        _n = _z = A;
        R[0x030 + Y] = A;
    LDB73:
        From(0xDB75); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xDB75) return;
        goto LDBC8;
    LDB79:
        A = R[(byte)(0x81 + X)];
        _n = _z = A;
        if (A != 0) goto LDBA8;
        Y = R[(byte)(0x3C + X)];
        Y--;
        C = Y >= 0x02;
        _n = _z = (byte)(Y - 0x02);
        if (Y < 0x02) goto LDB8B;
        A = Y;
        A &= 0x01;
        Y = A;
        goto LDB9C;
    LDB8B:
        From(0xDB8D); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xDB8D) return;
        A = R[0x0F];
        Add(0x20);
        C = A >= 0x40;
        _n = _z = (byte)(A - 0x40);
        if (A >= 0x40) goto LDBC8;
        A = R[0x51B + X];
        A &= 0x01;
        Y = A;
    LDB9C:
        A = Read(0xDB4F + Y);
        R[(byte)(0x71 + X)] = A;
        R[(byte)(0x81 + X)]++;
        A = 0x40;
        _n = _z = A;
        R[0x57E + X] = A;
    LDBA8:
        From(0xDBAA); SimpleHorizontalMovement_7DEB8(); if (_to != 0xDBAA) return;
        R[0x57E + X]--;
        _n = _z = R[0x57E + X];
        if (R[0x57E + X] != 0) goto LDBB4;
        A = 0x30;
        _n = _z = A;
        R[(byte)(0xAF + X)] = A;
    LDBB4:
        From(0xDBB6); SimpleVerticalMovement_7DEC8(); if (_to != 0xDBB6) return;
        A = R[(byte)(0x2A + X)];
        C = A >= 0x30;
        _n = _z = (byte)(A - 0x30);
        if (A >= 0x30) goto LDBC8;
        A = 0x30;
        R[(byte)(0x2A + X)] = A;
        A = 0x00;
        _n = _z = A;
        R[0x57E + X] = A;
        R[(byte)(0x81 + X)] = A;
    LDBC8:
        From(0xDBCA); At_7DE40(); if (_to != 0xDBCA) return;
        LinkCollisionDetection_7D6C1();
        return;
    }

    private void SpawnNewProjectile_7DBCE()
    {
        Y = 0x05;
        _n = _z = Y;
        From(0xDBD2); At_7DBFD(); if (_to != 0xDBD2) return;
        if (C) goto LDBF8;
        A = 0x04;
        R[0x087 + Y] = A;
        A = R[(byte)(0x4E + X)];
        R[0x054 + Y] = A;
        A = R[(byte)(0x3C + X)];
        R[0x042 + Y] = A;
        A = R[(byte)(0x2A + X)];
        R[0x030 + Y] = A;
        A = R[(byte)(0x60 + X)];
        R[0x066 + Y] = A;
        X = A;
        A = Read(0xDB50 + X);
        R[0x077 + Y] = A;
        X = R[0x10];
        _n = _z = X;
        C = false;
    LDBF8:
        Back();
        return;
    }

    private void SpawnNewBubbleOrRock_7DBFB()
    {
        Y = 0x03;
        _n = _z = Y;
        At_7DBFD(); return;
    }

    private void At_7DBFD()
    {
    LDBFD:
        A = R[0x087 + Y];
        if (A == 0) goto LDC07;
        Y--;
        _n = _z = Y;
        if (Y < 0x80) goto LDBFD;
        C = true;
        Back();
        return;
    LDC07:
        A = 0x01;
        R[0x020 + Y] = A;
        R[0x066 + Y] = A;
        A = (byte)(A >> 1);
        _n = _z = A;
        R[0x584 + Y] = A;
        C = false;
        Back();
        return;
    }

    private void EnemyRoutines1RaisingBubbles_7DC15()
    {
        R[(byte)(0xAF + X)]++;
        A = R[(byte)(0xAF + X)];
        A &= 0x1F;
        _n = _z = A;
        if (A != 0) goto LDC44;
        From(0xDC1F); SpawnNewBubbleOrRock_7DBFB(); if (_to != 0xDC1F) return;
        if (C) goto LDC44;
        A = 0x02;
        R[0x087 + Y] = A;
        A = R[0x72C];
        Add(R[0x51B + X]);
        A &= 0xF0;
        R[0x054 + Y] = A;
        A = R[0x72A];
        Add(0x00);
        R[0x042 + Y] = A;
        A = 0xE0;
        R[0x030 + Y] = A;
        A = 0xE4;
        _n = _z = A;
        R[0x584 + Y] = A;
    LDC44:
        Back();
        return;
    }

    private void DesertRocksInitializationRoutine_7DC4F()
    {
        A = R[0x12];
        A &= 0x1F;
        _n = _z = A;
        if (A != 0) goto LDC90;
        From(0xDC57); SpawnNewBubbleOrRock_7DBFB(); if (_to != 0xDC57) return;
        if (C) goto LDC90;
        A = R[0x51B + X];
        A &= 0x07;
        X = A;
        A = R[0x29];
        Add(Read(0xDC47 + X));
        R[0x030 + Y] = A;
        A = X;
        A &= 0x01;
        R[0x44C + Y] = A;
        X = A;
        A = R[0x72C];
        Add(Read(0xDC45 + X));
        R[0x054 + Y] = A;
        A = R[0x72A];
        Add(0x00);
        R[0x042 + Y] = A;
        A = Read(0xDBF9 + X);
        R[0x077 + Y] = A;
        X++;
        R[(byte)(0x66 + Y)] = X;
        X = R[0x10];
        A = 0x01;
        _n = _z = A;
        R[0x087 + Y] = A;
    LDC90:
        Back();
        return;
    }

    private void DetermineEnemyFacingDirectionRelativeToLink_7DC91()
    {
        Y = 0x01;
        A = R[0x4D];
        Add(0x08);
        Push(A);
        A = R[0x3B];
        Add(0x00);
        R[0x0E] = A;
        A = Pull();
        Sub(R[(byte)(0x4E + X)]);
        R[0x0F] = A;
        A = R[0x0E];
        Sub(R[(byte)(0x3C + X)]);
        if (A < 0x80) goto LDCAA;
        Y++;
    LDCAA:
        R[(byte)(0x60 + X)] = Y;
        Y--;
        _n = _z = Y;
        Back();
        return;
    }

    private void At_7DCAE()
    {
        A = R[0x504 + X];
        if (A != 0) goto LDCC2;
        A = 0x20;
        Y = R[0x414 + X];
        if (Y < 0x80) goto LDCBC;
        A = 0x00;
    LDCBC:
        R[0x504 + X] = A;
        R[(byte)(0xB6 + X)]++;
        _n = _z = R[(byte)(0xB6 + X)];
        Back();
        return;
    LDCC2:
        Y = R[(byte)(0xA1 + X)];
        A = Read(0x6E1D + Y);
        Y = R[0x504 + X];
        if (A == 0xFF) goto LDCDB;
        goto LEEB2;
    LDCDB:
        C = Y >= 0x68;
        _n = _z = (byte)(Y - 0x68);
        if (Y != 0x68) goto LDCED;
        A = 0xE8;
        R[0x74B] = A;
        A = 0x0F;
        R[0x725] = A;
        A = 0x80;
        _n = _z = A;
        R[0xEC] = A;
    LDCED:
        if (!C) goto LDCF5;
        From(0xDCF1); Display_7EF11(); if (_to != 0xDCF1) return;
        goto LDD27;
    LDCF5:
        A = R[0x29];
        _n = _z = A;
        R[0x2A] = A;
        From(0xDCFB); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xDCFB) return;
        A = R[0xCC];
        Add(Read(0xDCD1 + Y));
        R[0xCD] = A;
        A = R[0x80];
        R[0x81] = A;
        A = R[0x9F];
        R[0xA0] = A;
        A = 0x50;
        R[0x91] = A;
        A = 0x00;
        R[0xC9] = A;
        X = 0x01;
        R[0x11] = X;
        X++;
        _n = _z = X;
        R[0x753] = X;
        From(0xDD1D); At_7EC02(); if (_to != 0xDD1D) return;
        X = R[0x10];
        A = R[(byte)(0x4E + X)];
        Sub(R[0x72C]);
        _n = _z = A;
        R[0xCD] = A;
    LDD27:
        From(0xDD29); FUNCTIONCONVERT706And707ToRx5plusW_7CF30(); if (_to != 0xDD29) return;
        C = A >= 0x0F;
        _n = _z = (byte)(A - 0x0F);
        if (A != 0x0F) goto LDD31;
        Go(0x9764);
        return;
    LDD31:
        Go(0x9A46);
        return;
    LEEB2:
        C = Y >= 0x18;
        if (Y < 0x18) goto LEEC7;
        A = Y;
        R[0x40E + X] = A;
        A = R[(byte)(0x91 + X)];
        Push(A);
        Add(0x0F);
        _n = _z = A;
        R[(byte)(0x91 + X)] = A;
        From(0xEEC3); Display_7EF11(); if (_to != 0xEEC3) return;
        A = Pull();
        R[(byte)(0x91 + X)] = A;
    LEEC7:
        A = 0x00;
        R[0x40E + X] = A;
        Y = R[(byte)(0xA1 + X)];
        A = Read(0x6E1D + Y);
        Push(A);
        A = R[(byte)(0x2A + X)];
        R[0x00] = A;
        A = R[0xCD];
        R[0x01] = A;
        A = 0x02;
        R[0x02] = A;
        A = R[0x12];
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A &= 0x80;
        A |= 0x01;
        R[0x03] = A;
        Y = R[(byte)(0x91 + X)];
        A = R[0x504 + X];
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        X = A;
        A = Read(0xEEAD + X);
        X = A;
        _n = _z = X;
        From(0xEEFA); At_7F216(); if (_to != 0xEEFA) return;
        From(0xEEFD); At_7EF08(); if (_to != 0xEEFD) return;
        A = Pull();
        _n = _z = A;
        if (A < 0x80) { At_7EF06(); return; }
        X--;
        X--;
        _n = _z = X;
        At_7EF03(); return;
    }

    private void At_7DD34()
    {
        Y = R[(byte)(0xA1 + X)];
        A = Read(0x6E41 + Y);
        A &= 0x40;
        _n = _z = A;
        if (A == 0) { RemoveEnemyOrItem_7DD47(); return; }
        At_7DD3D(); return;
    }

    private void At_7DD3D()
    {
        Y = R[(byte)(0xBC + X)];
        _n = _z = Y;
        if (Y >= 0x80) { RemoveEnemyOrItem_7DD47(); return; }
        A = Read(Word(0xD6) + Y);
        A &= 0x7F;
        _n = _z = A;
        Write(Word(0xD6) + Y, A);
        RemoveEnemyOrItem_7DD47(); return;
    }

    private void RemoveEnemyOrItem_7DD47()
    {
        A = 0x00;
        _n = _z = A;
        R[(byte)(0xB6 + X)] = A;
        Back();
        return;
    }

    private void At_7DD6C()
    {
        A = R[0x504 + X];
        if (A == 0) goto LDDEC;
        Y = R[(byte)(0x91 + X)];
        A = R[0x414 + X];
        A &= 0x0F;
        X = A;
        A = Read(0xDD4C + X);
        R[0x201 + Y] = A;
        A = Read(0xDD5C + X);
        X = R[0x10];
        R[0x205 + Y] = A;
        A = 0x01;
        R[0x202 + Y] = A;
        R[0x206 + Y] = A;
        A = R[0x12];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        if (!C) goto LDD96;
        R[(byte)(0x2A + X)]--;
    LDD96:
        A = R[(byte)(0x2A + X)];
        R[0x200 + Y] = A;
        R[0x204 + Y] = A;
        A = R[0xCD];
        R[0x203 + Y] = A;
        C = false;
        Add(0x08);
        R[0x207 + Y] = A;
        A = R[0xC9];
        Push(A);
        A &= 0x08;
        if (A == 0) goto LDDB5;
        A = 0xF8;
        R[0x200 + Y] = A;
    LDDB5:
        A = Pull();
        A &= 0x04;
        _n = _z = A;
        if (A == 0) goto LDDBF;
        A = 0xF8;
        _n = _z = A;
        R[0x204 + Y] = A;
    LDDBF:
        Back();
        return;
    LDDEC:
        A = R[0x414 + X];
        _n = _z = A;
        if (A >= 0x80) { At_7DE20(); return; }
        Y = A;
        A = (byte)((Read(0xDDDC + Y) << 8 | Read(0xDDC0 + Y)) * Help.Experience);
        C = false;
        Add(R[0x756]);
        R[0x756] = A;
        A = (byte)((Read(0xDDDC + Y) << 8 | Read(0xDDC0 + Y)) * Help.Experience >> 8);
        Add(R[0x755]);
        R[0x755] = A;
        Y = R[(byte)(0xA1 + X)];
        A = Read(0x6E1D + Y);
        C = A >= 0xFF;
        _n = _z = (byte)(A - 0xFF);
        if (A != 0xFF) goto LDE1D;
        A = 0x80;
        R[(byte)(0x4E + X)] = A;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _n = _z = A;
        R[(byte)(0x2A + X)] = A;
        From(0xDE17); At_7DE20(); if (_to != 0xDE17) return;
        A = 0x08;
        _n = _z = A;
        R[(byte)(0xAF + X)] = A;
        Back();
        return;
    LDE1D:
        At_7DD34();
        return;
    }

    private void At_7DE20()
    {
        From(0xDE22); At_7DD34(); if (_to != 0xDE22) return;
        A = 0x02;
        R[0xEF] = A;
        A = R[0x48E + X];
        R[(byte)(0xAF + X)] = A;
        A = 0xFF;
        R[(byte)(0xBC + X)] = A;
        A = 0x01;
        R[(byte)(0xB6 + X)] = A;
        R[(byte)(0xA1 + X)] = A;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _n = _z = A;
        R[0x57E + X] = A;
        R[(byte)(0xC2 + X)] = A;
        Back();
        return;
    }

    private void At_7DE3D()
    {
        From(0xDE3F); At_7EA32(); if (_to != 0xDE3F) return;
        At_7DE40(); return;
    }

    private void At_7DE40()
    {
        Y = 0x01;
        X++;
        _n = _z = X;
        From(0xDE45); At_7F27D(); if (_to != 0xDE45) return;
        X = R[0x10];
        A = R[(byte)(0x1A + X)];
        C = A >= 0x02;
        _n = _z = (byte)(A - 0x02);
        if (A < 0x02) goto LDE51;
        At_7DD3D();
        return;
    LDE51:
        From(0xDE53); Display_7EF11(); if (_to != 0xDE53) return;
        At_7DE54(); return;
    }

    private void At_7DE54()
    {
        A = R[0xC9];
        A &= 0xFC;
        _n = _z = A;
        if (A == 0) goto LDE63;
        A = R[(byte)(0xA8 + X)];
        A &= 0x0F;
        _n = _z = A;
        R[(byte)(0xA8 + X)] = A;
        At_7DE6C();
        return;
    LDE63:
        From(0xDE65); At_7E48B(); if (_to != 0xDE65) return;
        From(0xDE68); SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677(); if (_to != 0xDE68) return;
        At_7E4D9();
        return;
    }

    private void At_7DE6C()
    {
        A = R[(byte)(0xA1 + X)];
        C = A >= 0x13;
        _n = _z = (byte)(A - 0x13);
        if (A == 0x13) goto LDEB7;
        C = A >= 0x03;
        _n = _z = (byte)(A - 0x03);
        if (A < 0x03) goto LDEB7;
        Y = 0x01;
        R[0x0F] = Y;
        A = R[0x72C];
        C = true;
        Sub(0x60);
        R[0x01] = A;
        A = R[0x72A];
        SubOnly(R[0x0F]);
        R[0x00] = A;
        R[0x00]++;
        A = R[0x72D];
        C = false;
        Add(0x60);
        R[0x03] = A;
        A = R[0x72B];
        AddOnly(R[0x0F]);
        R[0x02] = A;
        R[0x02]++;
        A = R[(byte)(0x4E + X)];
        C = A >= R[0x01];
        Y = R[(byte)(0x3C + X)];
        Y++;
        A = Y;
        Sub(R[0x00]);
        _n = _z = A;
        if (A >= 0x80) goto LDEB4;
        A = R[(byte)(0x4E + X)];
        C = A >= R[0x03];
        Y = R[(byte)(0x3C + X)];
        Y++;
        A = Y;
        Sub(R[0x02]);
        _n = _z = A;
        if (A >= 0x80) goto LDEB7;
    LDEB4:
        From(0xDEB6); At_7DD3D(); if (_to != 0xDEB6) return;
    LDEB7:
        Back();
        return;
    }

    private void SimpleHorizontalMovement_7DEB8()
    {
        X++;
        _n = _z = X;
        From(0xDEBB); XYMovementsRoutine_7D1CE(); if (_to != 0xDEBB) return;
        X--;
        _n = _z = X;
        Back();
        return;
    }

    private void Gravity_7DEBE()
    {
        From(0xDEC0); SimpleVerticalMovement_7DEC8(); if (_to != 0xDEC0) return;
        R[0x57E + X]++;
        R[0x57E + X]++;
        _n = _z = R[0x57E + X];
        Back();
        return;
    }

    private void SimpleVerticalMovement_7DEC8()
    {
        X++;
        _n = _z = X;
        From(0xDECB); At_7D20A(); if (_to != 0xDECB) return;
        X--;
        _n = _z = X;
        Back();
        return;
    }

    private void At_7DECE()
    {
        X++;
        _n = _z = X;
        From(0xDED1); ApplyGravityMotion_7D19B(); if (_to != 0xDED1) return;
        X--;
        _n = _z = X;
        Back();
        return;
    }

    private void At_7DED4()
    {
        A = X;
        C = false;
        Add(0x07);
        X = A;
        _n = _z = X;
        From(0xDEDB); XYMovementsRoutine_7D1CE(); if (_to != 0xDEDB) return;
        From(0xDEDE); At_7D20A(); if (_to != 0xDEDE) return;
        Y = 0x02;
        _n = _z = Y;
        From(0xDEE3); At_7F27D(); if (_to != 0xDEE3) return;
        X = R[0x10];
        _n = _z = X;
        Back();
        return;
    }

    private void SetTileAndMoveRight1Column_7DEE7()
    {
        Write(Word(0x0E) + Y, A);
        Y++;
        A = Y;
        A &= 0x0F;
        _n = _z = A;
        if (A != 0) goto LDF00;
        A = R[0x0E];
        C = false;
        Add(0xD0);
        R[0x0E] = A;
        if (!C) goto LDEFA;
        R[0x0F]++;
    LDEFA:
        A = R[0x730];
        A &= 0xF0;
        Y = A;
        _n = _z = Y;
    LDF00:
        Back();
        return;
    }

    private void At_7DF01()
    {
        A = R[0x75];
        _n = _z = A;
        From(0xDF05); At_7DF3F(); if (_to != 0xDF05) return;
        R[0x00] = A;
        A = Y;
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A |= R[0x00];
        R[0x0A] = A;
        R[0x77] = A;
        A = 0x08;
        R[0x00] = A;
        A = (byte)(A << 1);
        R[0x7D] = A;
        A = R[0x0A];
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        R[0x00] = (byte)(R[0x00] << 1 | (C ? 1 : 0));
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        R[0x00] = (byte)(R[0x00] << 1 | (C ? 1 : 0));
        R[0x01] = A;
        A = R[0x76];
        A &= 0x0F;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Add(R[0x01]);
        R[0x7A] = A;
        A = R[0x0A];
        A &= 0x10;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        A |= R[0x00];
        R[0x79] = A;
        A = 0x00;
        _n = _z = A;
        R[0x7E] = A;
        Back();
        return;
    }

    private void At_7DF3F()
    {
        Y = 0xFF;
    LDF41:
        Y++;
        C = true;
        Sub(0x0F);
        if (C) goto LDF41;
        Add(0x0F);
        _n = _z = A;
        Back();
        return;
    }

    private void SetTileAndGoDown1RowIn2x2TilesUnits_7DF4A()
    {
        Write(Word(0x0E) + Y, A);
        At_7DF4C(); return;
    }

    private void At_7DF4C()
    {
        A = R[0x730];
        C = false;
        Add(0x10);
        _n = _z = A;
        R[0x730] = A;
        Back();
        return;
    }

    private void At_7DF56()
    {
        Write(Word(0x0E) + Y, A);
        At_7DF58(); return;
    }

    private void At_7DF58()
    {
        A = Y;
        C = false;
        Add(0x10);
        Y = A;
        _n = _z = Y;
        Back();
        return;
    }

    private void ForestChopWithHammer_7DF79()
    {
        From(0xDF7B); Go(0x83CF); if (_to != 0xDF7B) return;
    LDF7C:
        A = Read(Word(0x0E) + Y);
        T = Read(0xDF5E + X);
        C = A >= T;
        _z = (byte)(A - T);
        if (_z == 0) goto LDF8B;
        X--;
        if (X < 0x80) goto LDF7C;
        X++;
        _n = _z = X;
        R[0x725] = X;
        Back();
        return;
    LDF8B:
        A = X;
        if (A == 0) goto LDFBD;
        A = R[0x706];
        C = A >= 0x02;
        _n = _z = (byte)(A - 0x02);
        if (A != 0x02) { At_7DFD1(); return; }
        if (X != 0x03) goto LDFB9;
        A = R[0x04];
        C = A >= 0x33;
        _n = _z = (byte)(A - 0x33);
        if (A != 0x33) { At_7DFD1(); return; }
        A = R[0x00];
        C = A >= 0x3E;
        _n = _z = (byte)(A - 0x3E);
        if (A != 0x3E) { At_7DFD1(); return; }
        A = 0x5C;
        R[0x305] = A;
        A = 0x5D;
        R[0x306] = A;
        A = 0x5E;
        R[0x30A] = A;
        A = 0x5F;
        R[0x30B] = A;
    LDFB9:
        A = 0x10;
        R[0xEB] = A;
    LDFBD:
        A = Read(0xDF62 + X);
        Write(Word(0x0E) + Y, A);
        C = X >= 0x02;
        _n = _z = (byte)(X - 0x02);
        if (X < 0x02) { At_7DFD1(); return; }
        X--;
        X--;
        Y = Read(0xDF66 + X);
        A = Read(0xDF68 + X);
        _n = _z = A;
        Write(0x6A00 + Y, A);
        At_7DFD1(); return;
    }

    private void At_7DFD1()
    {
        Back();
        return;
    }

    private void At_7DFD2()
    {
        From(0xDFD4); SwapToSavedPRG_7FFC9(); if (_to != 0xDFD4) return;
        From(0xDFD7); ForestChopWithHammer_7DF79(); if (_to != 0xDFD7) return;
        SwapToPRG0_7FFC5();
        return;
    }

    private void At_7DFDB()
    {
        From(0xDFDD); SwapToSavedPRG_7FFC9(); if (_to != 0xDFDD) return;
        From(0xDFE0); Set0E0FPointerAccordingToObjectGroup_7DFE4(); if (_to != 0xDFE0) return;
        SwapToPRG0_7FFC5();
        return;
    }

    private void Set0E0FPointerAccordingToObjectGroup_7DFE4()
    {
        A = Read(0x8500 + Y);
        R[0x0E] = A;
        A = Read(0x8501 + Y);
        _n = _z = A;
        R[0x0F] = A;
        Back();
        return;
    }

    private void OverworldBoundariesMountainOrWaterBank1_7DFEF()
    {
        From(0xDFF1); SwapToSavedPRG_7FFC9(); if (_to != 0xDFF1) return;
        From(0xDFF4); Go(0x83CF); if (_to != 0xDFF4) return;
        SwapToPRG0_7FFC5();
        return;
    }

    private void CheckForHiddenPalaceSpotBank1_7DFF8()
    {
        From(0xDFFA); SwapToSavedPRG_7FFC9(); if (_to != 0xDFFA) return;
        From(0xDFFD); Go(0x8368); if (_to != 0xDFFD) return;
        SwapToPRG0_7FFC5();
        return;
    }

    private void At_7E001()
    {
        From(0xE003); SwapToSavedPRG_7FFC9(); if (_to != 0xE003) return;
        A = Read(Word(0x0E) + Y);
        A &= 0x0F;
        R[0x02] = A;
        A = Read(Word(0x0E) + Y);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = true;
        Add(R[0x03]);
        _n = _z = A;
        R[0x03] = A;
        Push(A);
        From(0xE018); SwapToPRG0_7FFC5(); if (_to != 0xE018) return;
        A = Pull();
        _n = _z = A;
        Back();
        return;
    }

    private void TurnPalacesIntoStoneBank1_7E01B()
    {
        From(0xE01D); SwapToSavedPRG_7FFC9(); if (_to != 0xE01D) return;
        From(0xE020); Go(0x879B); if (_to != 0xE020) return;
        SwapToPRG0_7FFC5();
        return;
    }

    private void At_7E024()
    {
        From(0xE026); SwapToSavedPRG_7FFC9(); if (_to != 0xE026) return;
        From(0xE029); Go(0x83A1); if (_to != 0xE029) return;
        SwapToPRG0_7FFC5();
        return;
    }

    private void At_7E030()
    {
        A = 0xAF;
    LE032:
        R[0x29] = A;
        Y = 0x00;
        X = 0x00;
        _n = _z = X;
        From(0xE03A); At_7F27D(); if (_to != 0xE03A) return;
        From(0xE03D); At_7E070(); if (_to != 0xE03D) return;
        A = R[0xA7];
        if (A == 0) goto LE04B;
        A = R[0x29];
        C = true;
        Sub(0x10);
        C = A >= 0x10;
        if (A >= 0x10) goto LE032;
    LE04B:
        R[0x29]++;
        _n = _z = R[0x29];
        Back();
        return;
    }

    private void At_7E070()
    {
        From(0xE072); SwapToSavedPRG_7FFC9(); if (_to != 0xE072) return;
        From(0xE075); RelatedToLinkFallingInLavaWater_7E079(); if (_to != 0xE075) return;
        SwapToPRG0_7FFC5();
        return;
    }

    private void RelatedToLinkFallingInLavaWater_7E079()
    {
        X = 0x00;
        R[0xA7] = X;
        A = 0x07;
        C = false;
        Add(R[0x13]);
        Y = A;
        _n = _z = Y;
        From(0xE085); At_7E1B8(); if (_to != 0xE085) return;
        A = R[0x03];
        R[0x0D] = A;
        A = 0x05;
        C = false;
        Add(R[0x13]);
        Y = A;
        _n = _z = Y;
        From(0xE092); At_7E1B8(); if (_to != 0xE092) return;
        Y = 0x1D;
        _n = _z = Y;
        From(0xE097); GenericCollisionTestWithLevelObjects_7EAE8(); if (_to != 0xE097) return;
        A = 0x00;
        R[0x752] = A;
        A = R[0x03];
        T = Read(0x8520);
        C = A >= T;
        _z = (byte)(A - T);
        if (_z != 0) goto LE0B0;
        A = 0x01;
        R[0xE9] = A;
        A = 0x10;
        R[0x50C] = A;
        R[0xB5]++;
        _n = _z = R[0xB5];
        Back();
        return;
    LE0B0:
        _z = (byte)(A - Read(0x8521));
        if (_z == 0) goto LE0BA;
        _z = (byte)(A - Read(0x8522));
        if (_z != 0) goto LE0C5;
    LE0BA:
        Y = R[0x29];
        if (Y < 0xA5) goto LE0C5;
        Y = 0x20;
        R[0x752] = Y;
    LE0C5:
        T = Read(0x851F);
        C = A >= T;
        _z = (byte)(A - T);
        if (_z == 0) goto LE0FC;
        T = Read(0x851A);
        C = A >= T;
        _z = (byte)(A - T);
        if (_z == 0) goto LE0E6;
        T = Read(0x851C);
        C = A >= T;
        _z = (byte)(A - T);
        if (_z == 0) goto LE0E6;
        T = Read(0x851B);
        C = A >= T;
        _z = (byte)(A - T);
        if (_z == 0) goto LE0E6;
        T = Read(0x851D);
        C = A >= T;
        _z = (byte)(A - T);
        if (_z != 0) goto LE0F9;
        A = R[0x17];
        if (A != 0) goto LE0F9;
        R[0x70E]++;
        _n = _z = R[0x70E];
    LE0E5:
        Back();
        return;
    LE0E6:
        A = R[0xF7];
        A &= 0x08;
        if (A == 0) goto LE0F9;
        A = R[0x479];
        _n = _z = A;
        if (A != 0) goto LE0E5;
        R[0x75B]++;
        A = 0x16;
        _n = _z = A;
        At_7E187();
        return;
    LE0F9:
        goto LE12B;
    LE0FC:
        A = 0x8F;
        Y = R[0x02];
        _n = _z = Y;
        Write(Word(0x0E) + Y, A);
        From(0xE104); FindNextFree41AXOrSomethingAndWriteToAssociated_7E292(); if (_to != 0xE104) return;
        A = 0x81;
        R[0x41A + X] = A;
        A = 0x02;
        R[0xED] = A;
        A = R[0x29];
        C = false;
        AddOnly(0x20);
        A &= 0xF0;
        R[0x429 + X] = A;
        A = R[0x4D];
        C = false;
        Add(0x0F);
        A &= 0xF0;
        R[0x424 + X] = A;
        A = R[0x3B];
        AddOnly(0x00);
        R[0x41F + X] = A;
        X = 0x00;
    LE12B:
        A = R[0x5F];
        A = (byte)(A >> 1);
        C = false;
        Add(R[0x13]);
        R[0x00] = A;
        Push(A);
        A = 0x00;
        _n = _z = A;
        R[0x01] = A;
        From(0xE13A); At_7E1BE(); if (_to != 0xE13A) return;
        A = Pull();
        C = false;
        Add(0x02);
        Add(R[0x13]);
        R[0x00] = A;
        A = 0x00;
        _n = _z = A;
        R[0x01] = A;
        From(0xE149); At_7E1BE(); if (_to != 0xE149) return;
        A = R[0xB5];
        C = A >= 0x01;
        _n = _z = (byte)(A - 0x01);
        if (A != 0x01) { At_7E19D(); return; }
        A = R[0x503];
        if (A != 0) goto LE19E;
        A = R[0xC8];
        Y = R[0x728];
        if (Y == 0) goto LE16F;
        A &= 0x09;
        _n = _z = A;
        if (A == 0) goto LE16E;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        Y = A;
        Y++;
        C = Y >= R[0x5F];
        _n = _z = (byte)(Y - R[0x5F]);
        if (Y != R[0x5F]) goto LE16E;
        A = Y;
        A |= R[0xA7];
        _n = _z = A;
        R[0xA7] = A;
    LE16E:
        Back();
        return;
    LE16F:
        A &= 0x06;
        if (A == 0) goto LE19E;
        A &= 0x04;
        if (A == 0) goto LE179;
        R[0x3B]++;
    LE179:
        A = 0x00;
        R[0x13] = A;
        R[0x759] = A;
        R[0x75A] = A;
        R[0x70] = A;
        A = 0x10;
        _n = _z = A;
        At_7E187(); return;
    LE19E:
        A = R[0x13];
        if (A == 0) goto LE1A8;
        A = R[0x29];
        C = A >= 0xE4;
        if (A >= 0xE4) goto LE1AE;
    LE1A8:
        A = R[0x19];
        C = A >= 0x02;
        _n = _z = (byte)(A - 0x02);
        if (A < 0x02) { At_7E19D(); return; }
    LE1AE:
        A = 0x00;
        R[0x13] = A;
        R[0x736]++;
        _n = _z = R[0x736];
        At_7E18A();
        return;
    }

    private void At_7E187()
    {
        R[0x736] = A;
        At_7E18A(); return;
    }

    private void At_7E18A()
    {
        R[0x726]++;
        X = 0x05;
    LE18F:
        A = R[(byte)(0xB6 + X)];
        _n = _z = A;
        if (A == 0) goto LE198;
        From(0xE195); At_7DD3D(); if (_to != 0xE195) return;
        R[(byte)(0xB6 + X)]++;
    LE198:
        X--;
        if (X < 0x80) goto LE18F;
        X = R[0x10];
        _n = _z = X;
        At_7E19D(); return;
    }

    private void At_7E19D()
    {
        Back();
        return;
    }

    private void At_7E1B8()
    {
        R[0x00] = Y;
        A = 0x01;
        _n = _z = A;
        R[0x01] = A;
        At_7E1BE(); return;
    }

    private void At_7E1BE()
    {
    LE1BE:
        Y = R[0x00];
        _n = _z = Y;
        From(0xE1C2); GenericCollisionTestWithLevelObjects_7EAE8(); if (_to != 0xE1C2) return;
        From(0xE1C5); Go(0x850C); if (_to != 0xE1C5) return;
        if (!C) goto LE1D2;
        Y = R[0x00];
        A = R[(byte)(0xA7 + X)];
        A |= Read(0xE04E + Y);
        _n = _z = A;
        R[(byte)(0xA7 + X)] = A;
        Back();
        return;
    LE1D2:
        R[0x00]--;
        R[0x01]--;
        _n = _z = R[0x01];
        if (R[0x01] < 0x80) goto LE1BE;
        Back();
        return;
    }

    private void RelatedToBreakableBlock_7E1DD()
    {
        From(0xE1DF); SwapToSavedPRG_7FFC9(); if (_to != 0xE1DF) return;
        From(0xE1E2); RelatedToBreakableBlocks_7E1E6(); if (_to != 0xE1E2) return;
        SwapToPRG0_7FFC5();
        return;
    }

    private void RelatedToBreakableBlocks_7E1E6()
    {
        A = R[0x480];
        C = A >= 0xF8;
        _n = _z = (byte)(A - 0xF8);
        if (A >= 0xF8) goto LE234;
        Y = R[0x80];
        if (Y == 0x08) goto LE1F7;
        if (Y == 0x09) goto LE1F7;
    LE1F7:
        C = false;
        AddOnly(0x03);
        R[0x39] = A;
        A = R[0x47E];
        if (Y != 0x08) goto LE214;
        R[0x39]--;
        R[0x39]--;
        R[0x39]--;
        A = R[0xCC];
        C = false;
        Add(0x0A);
        Y = R[0x5F];
        Y--;
        AddOnly(Read(0xE1DB + Y));
    LE214:
        C = false;
        Add(0x04);
        Add(R[0x72C]);
        R[0x5D] = A;
        A = R[0x72A];
        Add(0x00);
        R[0x4B] = A;
        X = 0x10;
        Y = 0x1C;
        _n = _z = Y;
        From(0xE229); GenericCollisionTestWithLevelObjects_7EAE8(); if (_to != 0xE229) return;
        T = Read(0x851E);
        C = A >= T;
        _n = _z = (byte)(A - T);
        if (_z == 0) goto LE235;
        From(0xE231); Go(0x850C); if (_to != 0xE231) return;
        if (C) goto LE26A;
    LE234:
        Back();
        return;
    LE235:
        A = R[0x786];
        if (A == 0) goto LE26A;
        A = 0x42;
        Y = R[0x02];
        _n = _z = Y;
        Write(Word(0x0E) + Y, A);
        From(0xE242); FindNextFree41AXOrSomethingAndWriteToAssociated_7E292(); if (_to != 0xE242) return;
        A = 0x01;
        R[0x41A + X] = A;
        A = 0x04;
        R[0xED] = A;
        A = R[0x39];
        A &= 0xF0;
        R[0x429 + X] = A;
        A = R[0x5D];
        A &= 0xF0;
        R[0x424 + X] = A;
        A = R[0x4B];
        R[0x41F + X] = A;
        A = R[0x80];
        C = true;
        Sub(0x08);
        C = A >= 0x02;
        if (A < 0x02) goto LE28C;
        if (A >= 0x02) goto LE277;
    LE26A:
        A = R[0x80];
        C = true;
        Sub(0x08);
        C = A >= 0x02;
        _n = _z = (byte)(A - 0x02);
        if (A < 0x02) goto LE28B;
        A = 0x02;
        R[0xEC] = A;
    LE277:
        A = 0x18;
        R[0x502] = A;
        Y = 0x00;
        A = R[0x47E];
        C = A >= R[0xCC];
        if (A < R[0xCC]) goto LE286;
        Y++;
    LE286:
        A = Read(0xE1D9 + Y);
        _n = _z = A;
        R[0x70] = A;
    LE28B:
        Back();
        return;
    LE28C:
        A = 0x00;
        _n = _z = A;
        R[0x57D] = A;
        Back();
        return;
    }

    private void FindNextFree41AXOrSomethingAndWriteToAssociated_7E292()
    {
        X = 0x04;
    LE294:
        A = R[0x41A + X];
        if (A == 0) goto LE29E;
        X--;
        if (X < 0x80) goto LE294;
        X = 0x00;
    LE29E:
        Y = R[0x02];
        A = Y;
        R[0x42E + X] = A;
        A = R[0x0E];
        R[0x433 + X] = A;
        A = R[0x0F];
        _n = _z = A;
        R[0x438 + X] = A;
        Back();
        return;
    }

    private void LinkHitRoutine_7E2EF()
    {
        Y = R[(byte)(0xA1 + X)];
        A = R[0x518];
        if (A != 0) goto LE308;
        A = Read(0x6DD5 + Y);
        A &= 0x10;
        if (A == 0) goto LE305;
        A = 0x0A;
        C = Y >= 0x06;
        if (Y != 0x06) goto LE305;
        A = 0x14;
    LE305:
        R[0x5E8] = A;
    LE308:
        A = Read(0x6DF9 + Y);
        A &= 0x0F;
        _n = _z = A;
        At_7E30D(); return;
    }

    private void At_7E30D()
    {
        R[0x0C] = A;
        A = R[0x518];
        _n = _z = A;
        if (A != 0) goto LE368;
        A = 0x01;
        _n = _z = A;
        R[0xE9] = A;
        R[0x00] = A;
        From(0xE31C); SetLinksRecoil_7E399(); if (_to != 0xE31C) return;
        A = R[0x0C];
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        AddOnly(R[0x779]);
        Y = A;
        A = Read(0xE2AE + Y);
        Y = R[0x70F];
        if (Y == 0) goto LE32F;
        A = (byte)(A >> 1);
    LE32F:
        A = Softened(A);
        R[0x0C] = A;
        A = R[0x774];
        C = true;
        Sub(R[0x0C]);
        R[0x774] = A;
        A = R[0x74F];
        A |= 0x40;
        R[0x74F] = A;
        if (C) goto LE34C;
        A = 0x00;
        R[0x774] = A;
        R[0x494]++;
    LE34C:
        A = 0x20;
        R[0x50C] = A;
        A = 0x04;
        R[0x518] = A;
        A = 0x00;
        R[0x400] = A;
        A = R[0xA7];
        A &= 0xFB;
        R[0xA7] = A;
        A = 0xFE;
        _n = _z = A;
        R[0x57D] = A;
        C = true;
        Back();
        return;
    LE368:
        C = false;
        Back();
        return;
    }

    private void At_7E371()
    {
        A = 0x00;
        R[0x00] = A;
        A = R[0x0B];
        if (A != 0) goto LE381;
        A = 0x18;
        _n = _z = A;
        R[0x502] = A;
        From(0xE380); SetLinksRecoil_7E399(); if (_to != 0xE380) return;
    LE381:
        A = R[(byte)(0x60 + X)];
        _n = _z = A;
        Push(A);
        From(0xE386); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xE386) return;
        A = Pull();
        R[(byte)(0x60 + X)] = A;
        Y++;
        Y++;
        _n = _z = Y;
        At_7E38C(); return;
    }

    private void At_7E38C()
    {
        A = Read(0xE369 + Y);
        Y = R[0x40E + X];
        _n = _z = Y;
        if (Y == 0) goto LE395;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        _n = _z = A;
    LE395:
        R[0x43E + X] = A;
        Back();
        return;
    }

    private void SetLinksRecoil_7E399()
    {
        A = R[0xA7];
        A &= 0x03;
        R[0x0D] = A;
        A = R[(byte)(0x60 + X)];
        _n = _z = A;
        Push(A);
        From(0xE3A4); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xE3A4) return;
        A = Pull();
        R[(byte)(0x60 + X)] = A;
        Y++;
        C = Y >= R[0x0D];
        _n = _z = (byte)(Y - R[0x0D]);
        if (Y == R[0x0D]) { At_7E3B8(); return; }
        A = R[0x00];
        _n = _z = A;
        if (A == 0) { At_7E3B3(); return; }
        At_7E3B1(); return;
    }

    private void At_7E3B1()
    {
        Y++;
        Y++;
        _n = _z = Y;
        At_7E3B3(); return;
    }

    private void At_7E3B3()
    {
        A = Read(0xE36C + Y);
        _n = _z = A;
        R[0x70] = A;
        At_7E3B8(); return;
    }

    private void At_7E3B8()
    {
        Back();
        return;
    }

    private void At_7E3B9()
    {
        A = R[0x12];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        A = X;
        A &= 0x01;
        _n = _z = A;
        if (A != 0) goto LE3C7;
        Push(Flags);
        A = Pull();
        A ^= 0x01;
        Push(A);
        Flags = Pull();
    LE3C7:
        if (C) { At_7E3B8(); return; }
        From(0xE3CB); At_7E469(); if (_to != 0xE3CB) return;
        Y = R[(byte)(0x87 + X)];
        A = Read(0x6D17 + Y);
        A &= 0xC0;
        C = A >= 0x80;
        if (A != 0x80) goto LE3DD;
        Y = R[0x710];
        _n = _z = Y;
        if (Y == 0) goto LE442;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
    LE3DD:
        R[0xD9] = A;
        Y = 0x02;
        A = R[(byte)(0x77 + X)];
        if (A == 0) goto LE3ED;
        if (A >= 0x80) goto LE3E8;
        Y--;
    LE3E8:
        A = Y;
        C = A >= R[(byte)(0x66 + X)];
        _n = _z = (byte)(A - R[(byte)(0x66 + X)]);
        if (A != R[(byte)(0x66 + X)]) { At_7E441(); return; }
    LE3ED:
        A = R[0x13];
        _n = _z = A;
        if (A != 0) goto LE442;
        From(0xE3F3); At_7E9D8(); if (_to != 0xE3F3) return;
        From(0xE3F6); IdemMaybe_7E9F9(); if (_to != 0xE3F6) return;
        if (!C) goto LE442;
        A = R[0xD9];
        if (A == 0) goto LE413;
        C = A >= 0x40;
        _n = _z = (byte)(A - 0x40);
        if (A == 0x40) { At_7E431(); return; }
        A = R[0x710];
        if (A == 0) goto LE413;
        A = 0x00;
        _n = _z = A;
        R[0x44C + X] = A;
        From(0xE40D); At_7E431(); if (_to != 0xE40D) return;
        R[(byte)(0x77 + X)] = (byte)(R[(byte)(0x77 + X)] << 1);
        C = (R[(byte)(0x77 + X)] & 0x80) != 0;
        R[(byte)(0x77 + X)] = (byte)(R[(byte)(0x77 + X)] << 1);
        _n = _z = R[(byte)(0x77 + X)];
        Back();
        return;
    LE413:
        Y = R[(byte)(0x87 + X)];
        A = Read(0x6D17 + Y);
        Y = 0x10;
        A &= 0x10;
        if (A == 0) goto LE424;
        A = 0x02;
        R[0xEC] = A;
        Y = 0x00;
    LE424:
        R[0xEE] = Y;
        R[(byte)(0x30 + X)]--;
        R[(byte)(0x30 + X)]--;
        A = 0xF2;
        _n = _z = A;
        R[(byte)(0x87 + X)] = A;
        Back();
        return;
    LE442:
        From(0xE444); At_7E975(); if (_to != 0xE444) return;
        From(0xE447); IdemMaybe_7E9F9(); if (_to != 0xE447) return;
        if (!C) { At_7E441(); return; }
        Y = R[(byte)(0x87 + X)];
        A = Read(0x6D17 + Y);
        A &= 0x20;
        if (A != 0) goto LE457;
        A = 0x00;
        R[(byte)(0x87 + X)] = A;
    LE457:
        A = R[0x518];
        _n = _z = A;
        if (A != 0) { At_7E441(); return; }
        A = Read(0x6D17 + Y);
        A &= 0x07;
        _n = _z = A;
        From(0xE463); At_7E30D(); if (_to != 0xE463) return;
        Y = R[(byte)(0x66 + X)];
        _n = _z = Y;
        At_7E3B1();
        return;
    }

    private void At_7E431()
    {
        A = 0x10;
        R[0xEE] = A;
        Y = R[(byte)(0x66 + X)];
        A = Read(0xE42E + Y);
        R[(byte)(0x77 + X)] = A;
        A = 0xF8;
        _n = _z = A;
        R[0x584 + X] = A;
        At_7E441(); return;
    }

    private void At_7E441()
    {
        Back();
        return;
    }

    private void At_7E469()
    {
        Y = R[(byte)(0x87 + X)];
        A = Read(0x6D17 + Y);
        Y = 0x03;
        A &= 0x08;
        if (A == 0) goto LE476;
        Y = 0x0A;
    LE476:
        R[0x06] = Y;
        A = R[(byte)(0x30 + X)];
        C = false;
        AddOnly(0x07);
        R[0x05] = A;
        A = 0x02;
        R[0x07] = A;
        A = R[0xCE];
        C = false;
        Add(0x03);
        _n = _z = A;
        R[0x04] = A;
        At_7E48A(); return;
    }

    private void At_7E48A()
    {
        Back();
        return;
    }

    private void At_7E48B()
    {
        A = R[(byte)(0xB6 + X)];
        C = A >= 0x01;
        _n = _z = (byte)(A - 0x01);
        if (A != 0x01) goto LE4BB;
        A = R[0x40E + X];
        _n = _z = A;
        if (A != 0) goto LE4BB;
        Y = 0x01;
    LE498:
        R[0x11] = Y;
        A = R[0x08D + Y];
        _n = _z = A;
        if (A == 0) goto LE4B8;
        if (A >= 0x80) goto LE4B8;
        From(0xE4A3); At_7E4BC(); if (_to != 0xE4A3) return;
        A = 0x01;
        _n = _z = A;
        R[0x0B] = A;
        From(0xE4AA); At_7E694(); if (_to != 0xE4AA) return;
        Y = R[0x11];
        if (!C) goto LE4B8;
        A = R[0x06D + Y];
        Y = A;
        _n = _z = Y;
        At_7E38C();
        return;
    LE4B8:
        Y--;
        _n = _z = Y;
        if (Y < 0x80) goto LE498;
    LE4BB:
        Back();
        return;
    }

    private void At_7E4BC()
    {
        A = R[0x05A + Y];
        C = true;
        SubOnly(R[0x72C]);
        C = false;
        AddOnly(0x02);
        R[0x00] = A;
        A = 0x04;
        R[0x02] = A;
        A = R[0x036 + Y];
        C = false;
        Add(0x04);
        R[0x01] = A;
        A = 0x06;
        _n = _z = A;
        R[0x03] = A;
        Back();
        return;
    }

    private void At_7E4D9()
    {
        A = R[(byte)(0xA1 + X)];
        if (A == 0x13) goto LE4F7;
        Y = R[0x707];
        Y--;
        if (Y < 0x02) goto LE4F7;
        A = R[0x12];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        A = X;
        A &= 0x01;
        _n = _z = A;
        if (A != 0) goto LE4F5;
        Push(Flags);
        A = Pull();
        A ^= 0x01;
        Push(A);
        Flags = Pull();
    LE4F5:
        if (C) goto LE54F;
    LE4F7:
        A = R[(byte)(0xB6 + X)];
        C = A >= 0x01;
        if (A != 0x01) goto LE54F;
        A = R[0x40E + X];
        if (A != 0) goto LE54F;
        A = R[0xC8];
        A &= 0x06;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        A |= R[0xC9];
        A &= 0xFC;
        _n = _z = A;
        if (A != 0) goto LE54F;
        From(0xE50F); At_7E942(); if (_to != 0xE50F) return;
        From(0xE512); At_7E975(); if (_to != 0xE512) return;
        From(0xE515); IdemMaybe_7E9F9(); if (_to != 0xE515) return;
        if (!C) goto LE54F;
        A = R[(byte)(0xA8 + X)];
        A |= 0x10;
        R[(byte)(0xA8 + X)] = A;
        A = R[(byte)(0xA1 + X)];
        C = A >= 0x01;
        _n = _z = (byte)(A - 0x01);
        if (A != 0x01) goto LE555;
        A = R[(byte)(0xAF + X)];
        A &= 0x7F;
        C = A >= 0x08;
        _n = _z = (byte)(A - 0x08);
        if (A < 0x08) goto LE538;
        C = A >= 0x0E;
        _n = _z = (byte)(A - 0x0E);
        if (A < 0x0E) goto LE555;
        C = A >= 0x10;
        _n = _z = (byte)(A - 0x10);
        if (A == 0x10) goto LE555;
        C = A >= 0x11;
        _n = _z = (byte)(A - 0x11);
        if (A == 0x11) goto LE555;
    LE538:
        From(0xE53A); GetItem_7E771(); if (_to != 0xE53A) return;
        A = 0x70;
        R[0x49C] = A;
        A = 0x00;
        R[0x57D] = A;
        R[0x70] = A;
        A = R[(byte)(0xAF + X)];
        A &= 0x7F;
        _n = _z = A;
        R[0x49D] = A;
        Back();
        return;
    LE54F:
        A = R[(byte)(0xA8 + X)];
        A &= 0xEF;
        _n = _z = A;
        R[(byte)(0xA8 + X)] = A;
    LE555:
        Back();
        return;
    }

    private void At_7E558()
    {
        A = R[0x710];
        _n = _z = A;
        if (A != 0) { At_7E563(); return; }
        A = R[(byte)(0xA1 + X)];
        C = A >= 0x17;
        _n = _z = (byte)(A - 0x17);
        if (A >= 0x17) { At_7E579(); return; }
        At_7E563(); return;
    }

    private void At_7E563()
    {
        From(0xE565); CheckIfShieldProtectsFromSwordHit_7E5F3(); if (_to != 0xE565) return;
        From(0xE568); At_7E9D8(); if (_to != 0xE568) return;
        From(0xE56B); IdemMaybe_7E9F9(); if (_to != 0xE56B) return;
        if (!C) { At_7E579(); return; }
        A = 0x02;
        R[0xEC] = A;
        A = 0x00;
        _n = _z = A;
        R[0x0B] = A;
        At_7E371();
        return;
    }

    private void At_7E579()
    {
        From(0xE57B); CheckIfShieldProtectsFromSwordHit_7E5F3(); if (_to != 0xE57B) return;
        From(0xE57E); At_7E975(); if (_to != 0xE57E) return;
        From(0xE581); IdemMaybe_7E9F9(); if (_to != 0xE581) return;
        if (!C) { At_7E5F2(); return; }
        From(0xE586); LinkHitRoutine_7E2EF(); if (_to != 0xE586) return;
        if (!C) goto LE59B;
        A = R[0x444 + X];
        C = A >= 0x02;
        _n = _z = (byte)(A - 0x02);
        if (A < 0x02) goto LE59B;
        C = (R[0x57D] & 0x80) != 0;
        R[0x57D] = (byte)(R[0x57D] << 1);
        _n = _z = R[0x57D];
        From(0xE595); DetermineEnemyFacingDirectionRelativeToLink_7DC91(); if (_to != 0xE595) return;
        A = Read(0xE556 + Y);
        _n = _z = A;
        R[0x70] = A;
    LE59B:
        Back();
        return;
    }

    private void At_7E5BA()
    {
        A = R[(byte)(0x2A + X)];
        Y = R[0x444 + X];
        C = false;
        Add(Read(0xE59C + Y));
        R[0x05] = A;
        A = Read(0xE5A3 + Y);
        R[0x07] = A;
        A = R[0xCD];
        Add(Read(0xE5AA + Y));
        R[0x04] = A;
        A = Read(0xE5B1 + Y);
        R[0x06] = A;
        if (Y >= 0x02) goto LE5E5;
        A = R[(byte)(0x60 + X)];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        if (!C) goto LE5E5;
        A = R[0x04];
        Add(0x0D);
        R[0x04] = A;
    LE5E5:
        C = Y >= 0x04;
        _n = _z = (byte)(Y - 0x04);
        if (Y != 0x04) { At_7E5F2(); return; }
        Y = R[(byte)(0x60 + X)];
        A = R[0x04];
        Add(Read(0xE5B7 + Y));
        _n = _z = A;
        R[0x04] = A;
        At_7E5F2(); return;
    }

    private void At_7E5F2()
    {
        Back();
        return;
    }

    private void CheckIfShieldProtectsFromSwordHit_7E5F3()
    {
        Y = R[(byte)(0x91 + X)];
        A = R[0x210 + Y];
        C = false;
        Add(0x09);
        R[0x05] = A;
        A = 0x01;
        R[0x07] = A;
        A = R[0x213 + Y];
        R[0x04] = A;
        A = 0x0E;
        R[0x06] = A;
        A = R[0x04];
        Add(R[0x06]);
        _n = _z = A;
        if (!C) { At_7E616(); return; }
        A = R[0x04];
        A ^= 0xFF;
        _n = _z = A;
        R[0x06] = A;
        At_7E616(); return;
    }

    private void At_7E616()
    {
        Back();
        return;
    }

    private void At_7E617()
    {
        A = R[0xC8];
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        A &= 0x0C;
        A |= R[0xC9];
        A &= 0xFC;
        _n = _z = A;
        if (A != 0) { At_7E616(); return; }
        A = R[(byte)(0x2A + X)];
        Add(0x10);
        C = A >= 0x30;
        _n = _z = (byte)(A - 0x30);
        if (A < 0x30) { At_7E616(); return; }
        From(0xE62C); At_7E5BA(); if (_to != 0xE62C) return;
        Y = 0x01;
    LE62F:
        R[0x11] = Y;
        A = R[0x08D + Y];
        _n = _z = A;
        if (A == 0) goto LE649;
        if (A >= 0x80) goto LE649;
        From(0xE63A); At_7E4BC(); if (_to != 0xE63A) return;
        From(0xE63D); IdemMaybe_7E9F9(); if (_to != 0xE63D) return;
        Y = R[0x11];
        if (!C) goto LE649;
        A = 0x02;
        _n = _z = A;
        R[0xEC] = A;
        From(0xE648); At_7E6E8(); if (_to != 0xE648) return;
    LE649:
        Y--;
        _n = _z = Y;
        if (Y < 0x80) goto LE62F;
        From(0xE64E); At_7E9A2(); if (_to != 0xE64E) return;
        From(0xE651); IdemMaybe_7E9F9(); if (_to != 0xE651) return;
        if (!C) { At_7E616(); return; }
        At_7E654(); return;
    }

    private void At_7E654()
    {
        A = 0x02;
        R[0xEC] = A;
        A = 0x00;
        R[0x0B] = A;
        A = Pull();
        A = Pull();
        A = R[0x80];
        C = A >= 0x09;
        _n = _z = (byte)(A - 0x09);
        if (A != 0x09) goto LE66A;
        A = 0xFE;
        _n = _z = A;
        R[0x57D] = A;
        Back();
        return;
    LE66A:
        At_7E371();
        return;
    }

    private void SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677()
    {
        A = R[0x480];
        C = A >= 0xF8;
        _n = _z = (byte)(A - 0xF8);
        if (A == 0xF8) { At_7E6A6(); return; }
        Y = R[(byte)(0xA1 + X)];
        A = Read(0x6E41 + Y);
        A &= 0x10;
        _n = _z = A;
        if (A != 0) { At_7E6A6(); return; }
        A = R[(byte)(0xB6 + X)];
        C = A >= 0x01;
        _n = _z = (byte)(A - 0x01);
        if (A != 0x01) { At_7E6A6(); return; }
        From(0xE68F); At_7E9A2(); if (_to != 0xE68F) return;
        A = 0x00;
        _n = _z = A;
        R[0x0B] = A;
        At_7E694(); return;
    }

    private void At_7E694()
    {
        Y = R[(byte)(0xA1 + X)];
        C = Y >= 0x13;
        _n = _z = (byte)(Y - 0x13);
        if (Y == 0x13) { At_7E6AC(); return; }
        C = Y >= 0x02;
        _n = _z = (byte)(Y - 0x02);
        if (Y == 0x02) { At_7E6AC(); return; }
        From(0xE6A0); At_7E942(); if (_to != 0xE6A0) return;
        From(0xE6A3); IdemMaybe_7E9F9(); if (_to != 0xE6A3) return;
        if (C) goto LE6AE;
        At_7E6A6(); return;
    LE6AE:
        Y = R[(byte)(0xA1 + X)];
        A = R[0x0B];
        if (A != 0) goto LE6BE;
        A = Read(0x6DD5 + Y);
        A &= 0x20;
        _n = _z = A;
        if (A == 0) goto LE6BE;
        At_7E654();
        return;
    LE6BE:
        A = R[0x0B];
        if (A != 0) goto LE6CB;
        C = Y >= 0x01;
        if (Y != 0x01) goto LE6CB;
        A = R[0x40E + X];
        _n = _z = A;
        if (A != 0) { At_7E6AC(); return; }
    LE6CB:
        A = R[0x0B];
        if (A == 0) goto LE6F3;
        A = Read(0x6DD5 + Y);
        A &= 0x20;
        if (A == 0) goto LE6DD;
        Y = R[0x11];
        A = R[0x5CA + Y];
        if (A != 0) goto LE6E6;
    LE6DD:
        Y = R[(byte)(0xA1 + X)];
        A = Read(0x6DF9 + Y);
        A &= 0x20;
        if (A == 0) goto LE6F3;
    LE6E6:
        Y = R[0x11];
        _n = _z = Y;
        At_7E6E8(); return;
    LE6F3:
        A = R[0x80];
        C = A >= 0x08;
        if (A != 0x08) goto LE708;
        A = R[0x0B];
        if (A != 0) goto LE708;
        A = R[0x29];
        C = A >= R[(byte)(0x2A + X)];
        _n = _z = (byte)(A - R[(byte)(0x2A + X)]);
        if (A < R[(byte)(0x2A + X)]) { At_7E6A6(); return; }
        A = 0x00;
        R[0x57D] = A;
    LE708:
        A = R[(byte)(0xA8 + X)];
        A &= 0x20;
        _n = _z = A;
        if (A != 0) { At_7E6AD(); return; }
        A = R[(byte)(0xA8 + X)];
        A |= 0x20;
        R[(byte)(0xA8 + X)] = A;
        A = R[0x80];
        C = A >= 0x09;
        if (A != 0x09) goto LE723;
        A = R[0x0B];
        if (A != 0) goto LE723;
        A = 0xFE;
        R[0x57D] = A;
    LE723:
        Y = R[0x777];
        _n = _z = Y;
        At_7E726(); return;
    }

    private void At_7E6A6()
    {
        A = R[(byte)(0xA8 + X)];
        A &= 0xDF;
        _n = _z = A;
        R[(byte)(0xA8 + X)] = A;
        At_7E6AC(); return;
    }

    private void At_7E6AC()
    {
        C = false;
        At_7E6AD(); return;
    }

    private void At_7E6AD()
    {
        Back();
        return;
    }

    private void At_7E6E8()
    {
        A = 0x00;
        R[0x07D + Y] = A;
        A = 0xF2;
        _n = _z = A;
        R[0x08D + Y] = A;
        Back();
        return;
    }

    private void At_7E726()
    {
        A = 0x30;
        R[0x40E + X] = A;
        A = 0x10;
        R[0xED] = A;
        A = R[(byte)(0xC2 + X)];
        C = true;
        Sub(Help.StrongSword ? A : Read(0xE66C + Y));
        _z = A;
        R[(byte)(0xC2 + X)] = A;
        if (_z == 0) goto LE74C;
        if (!C) goto LE74C;
        A = R[(byte)(0xA1 + X)];
        if (A == 0x01) goto LE755;
        A = R[0x80];
        C = A >= 0x09;
        _n = _z = (byte)(A - 0x09);
        if (A == 0x09) goto LE74A;
        From(0xE749); At_7E371(); if (_to != 0xE749) return;
    LE74A:
        C = true;
        Back();
        return;
    LE74C:
        Y = R[(byte)(0xA1 + X)];
        C = Y >= 0x01;
        _n = _z = (byte)(Y - 0x01);
        if (Y == 0x01) goto LE755;
        MonsterDeath_7E880();
        return;
    LE755:
        A = R[(byte)(0xAF + X)];
        A &= 0x7F;
        C = A >= 0x08;
        if (A < 0x08) goto LE769;
        C = A >= 0x0E;
        _n = _z = (byte)(A - 0x0E);
        if (A < 0x0E) { GetItem_7E771(); return; }
        C = A >= 0x10;
        _n = _z = (byte)(A - 0x10);
        if (A == 0x10) { GetItem_7E771(); return; }
        C = A >= 0x11;
        _n = _z = (byte)(A - 0x11);
        if (A == 0x11) { GetItem_7E771(); return; }
    LE769:
        A = 0x00;
        _n = _z = A;
        R[0x40E + X] = A;
        R[0xED] = A;
        Back();
        return;
    }

    private void GetItem_7E771()
    {
        A = R[(byte)(0xAF + X)];
        if (A >= 0x80) goto LE77D;
        A = R[(byte)(0x3C + X)];
        X = A;
        _n = _z = X;
        From(0xE77A); SetItemRAMBitTo0Bits03_7C295(); if (_to != 0xE77A) return;
        X = R[0x10];
    LE77D:
        A = R[(byte)(0xAF + X)];
        A &= 0x7F;
        Y = A;
        C = Y >= 0x08;
        if (Y >= 0x08) goto LE79A;
        A = 0xA0;
        R[0x74B] = A;
        A = 0x10;
        R[0xEB] = A;
        A = Read(0x0785 + Y);
        A |= 0x01;
        _n = _z = A;
        Write(0x0785 + Y, A);
    LE797:
        RemoveEnemyOrItem_7DD47();
        return;
    LE79A:
        A = 0x08;
        R[0xEF] = A;
        C = Y >= 0x08;
        if (Y != 0x08) goto LE7BB;
        A = R[0x728];
        if (A == 0) goto LE7B5;
        A = 0x00;
        R[0x728] = A;
        A = R[0x7FB];
        if (A != 0) goto LE7B5;
        A = 0x02;
        R[0xEB] = A;
    LE7B5:
        R[0x793]++;
        _n = _z = R[0x793];
        goto LE797;
    LE7BB:
        C = Y >= 0x0E;
        _n = _z = (byte)(Y - 0x0E);
        if (Y < 0x0E) goto LE7F4;
        if (Y >= 0x10) goto LE80C;
        A = 0x10;
        R[0xEB] = A;
        A = 0x00;
        R[0xEF] = A;
        A = Y;
        X = A;
        T = (byte)(Read(0x0775 + X) + 1);
        Write(0x0775 + X, T);
        if (X != 0x0E) goto LE7E3;
        Y = Read(0x0775 + X);
        if (Y < 0x07) goto LE7E3;
        A = R[0x79D];
        A |= 0x08;
        R[0x79D] = A;
    LE7E3:
        A = Y;
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        R[0x6FE + X] = A;
        X = R[0x10];
        _n = _z = X;
        RemoveEnemyOrItem_7DD47();
        return;
    LE7F4:
        From(0xE7F6); MonsterDeath_7E880(); if (_to != 0xE7F6) return;
        A = R[(byte)(0xAF + X)];
        A &= 0x7F;
        Y = A;
        A = Read(0xE7E6 + Y);
        R[0x414 + X] = A;
        A = 0x08;
        R[0xEF] = A;
        A = 0x00;
        _n = _z = A;
        R[0x504 + X] = A;
        Back();
        return;
    LE80C:
        A = 0x10;
        R[0xEB] = A;
        A = 0x00;
        R[0xEF] = A;
        C = Y >= 0x12;
        if (Y != 0x12) goto LE81D;
        R[0x700]++;
        _n = _z = R[0x700];
        if (_z != 0) goto LE86D;
    LE81D:
        C = Y >= 0x13;
        if (Y != 0x13) goto LE82B;
        A = R[0x79C];
        A |= 0x20;
        _n = _z = A;
        R[0x79C] = A;
        if (_z != 0) goto LE86D;
    LE82B:
        C = Y >= 0x14;
        if (Y != 0x14) goto LE839;
        A = R[0x798];
        A |= 0x10;
        _n = _z = A;
        R[0x798] = A;
        if (_z != 0) goto LE86D;
    LE839:
        C = Y >= 0x15;
        if (Y != 0x15) goto LE847;
        A = R[0x79A];
        A |= 0x40;
        _n = _z = A;
        R[0x79A] = A;
        if (_z != 0) goto LE86D;
    LE847:
        A = 0x08;
        R[0xEF] = A;
        A = 0x00;
        R[0xEB] = A;
        A = 0x10;
        R[0x5E2] = A;
        A = R[0x783];
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        R[0x5E3] = A;
        A = Y;
        C = true;
        SubOnly(0x10);
        Y = A;
        A = R[0x70C];
        C = false;
        Add(R[0x5E2 + Y]);
        _n = _z = A;
        R[0x70C] = A;
    LE86D:
        RemoveEnemyOrItem_7DD47();
        return;
    }

    private void MonsterDeath_7E880()
    {
        Y = R[(byte)(0xA1 + X)];
        A = Read(0x6DD5 + Y);
        A &= 0x0F;
        R[0x414 + X] = A;
        A = Read(0x6DF9 + Y);
        A &= 0xC0;
        if (A == 0) goto LE8BF;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        X = A;
        Y = A;
        R[0x5DE + X]++;
        A = R[0x5DE + X];
        C = A >= 0x06;
        if (A != 0x06) goto LE8BF;
        A = 0x00;
        R[0x5DE + X] = A;
        X = R[0x10];
        R[0x414 + X] = (byte)(R[0x414 + X] >> 1 | (C ? 0x80 : 0));
        A = R[0x51B + X];
        A &= 0x07;
        C = Y >= 0x02;
        if (Y != 0x02) goto LE8B8;
        Add(0x07);
    LE8B8:
        Y = A;
        A = Read(0xE870 + Y);
        R[0x48E + X] = A;
    LE8BF:
        X = R[0x10];
        A = 0x25;
        R[0x504 + X] = A;
        A = 0x00;
        R[0x43E + X] = A;
        A = 0x02;
        R[(byte)(0xB6 + X)] = A;
        A = 0x04;
        _n = _z = A;
        R[0xEF] = A;
        C = true;
        Back();
        return;
    }

    private void ChangeEnemyFacingDirectionAndXVelocity_7E8EB()
    {
        A = R[(byte)(0x60 + X)];
        A ^= 0x03;
        R[(byte)(0x60 + X)] = A;
        A = R[(byte)(0x71 + X)];
        A ^= 0xFF;
        Y = A;
        Y++;
        _n = _z = Y;
        R[(byte)(0x71 + X)] = Y;
        Back();
        return;
    }

    private void At_7E942()
    {
        Y = R[(byte)(0xA1 + X)];
        A = Read(0x6E1D + Y);
        A = (byte)(A << 1);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Y = A;
        A = R[0xCD];
        _n = _z = A;
        At_7E94C(); return;
    }

    private void At_7E94C()
    {
        C = false;
        AddOnly(Read(0xE8FA + Y));
        R[0x04] = A;
        A = Read(0xE8FB + Y);
        R[0x06] = A;
        A = R[(byte)(0x2A + X)];
        C = false;
        Add(Read(0xE8FC + Y));
        R[0x05] = A;
        A = Read(0xE8FD + Y);
        R[0x07] = A;
        A = R[0x04];
        Add(R[0x06]);
        _n = _z = A;
        if (!C) goto LE970;
        A = R[0x04];
        A ^= 0xFF;
        _n = _z = A;
        R[0x06] = A;
    LE970:
        Back();
        return;
    }

    private void At_7E975()
    {
        A = R[0xCC];
        C = false;
        AddOnly(0x09);
        R[0x00] = A;
        A = 0x0D;
        R[0x02] = A;
        Y = R[0x17];
        A = R[0x29];
        C = false;
        Add(Read(0xE971 + Y));
        R[0x01] = A;
        A = Read(0xE973 + Y);
        R[0x03] = A;
        A = R[0x00];
        Add(R[0x02]);
        _n = _z = A;
        if (!C) goto LE99B;
        A = R[0x00];
        A ^= 0xFF;
        _n = _z = A;
        R[0x02] = A;
    LE99B:
        Back();
        return;
    }

    private void At_7E9A2()
    {
        Y = 0x00;
        A = R[0x47E];
        Push(A);
        if (A >= R[0xCC]) goto LE9AD;
        Y++;
    LE9AD:
        A = Pull();
        C = false;
        AddOnly(Read(0xE99C + Y));
        R[0x00] = A;
        A = 0x0E;
        R[0x02] = A;
        Y = 0x00;
        A = R[0x80];
        if (A == 0x08) goto LE9C4;
        if (A != 0x09) goto LE9C5;
    LE9C4:
        Y++;
    LE9C5:
        A = R[0x480];
        C = false;
        Add(Read(0xE99E + Y));
        R[0x01] = A;
        A = Read(0xE9A0 + Y);
        _n = _z = A;
        R[0x03] = A;
        Back();
        return;
    }

    private void At_7E9D8()
    {
        Y = R[0x9F];
        Y--;
        A = R[0xCC];
        C = false;
        AddOnly(0x08);
        C = false;
        AddOnly(Read(0xE9D4 + Y));
        R[0x00] = A;
        A = 0x05;
        R[0x02] = A;
        Y = R[0x17];
        A = R[0x29];
        C = false;
        Add(Read(0xE9D6 + Y));
        R[0x01] = A;
        A = 0x0C;
        _n = _z = A;
        R[0x03] = A;
        Back();
        return;
    }

    private void IdemMaybe_7E9F9()
    {
        X = 0x01;
    LE9FB:
        A = R[(byte)(0x04 + X)];
        C = true;
        SubOnly(R[(byte)(0x00 + X)]);
        C = false;
        AddOnly(R[(byte)(0x06 + X)]);
        R[0x0F] = A;
        A = R[(byte)(0x02 + X)];
        C = false;
        Add(R[(byte)(0x06 + X)]);
        C = A >= R[0x0F];
        if (A < R[0x0F]) goto LEA11;
        X--;
        if (X < 0x80) goto LE9FB;
    LEA11:
        X = R[0x10];
        _n = _z = X;
        Back();
        return;
    }

    private void At_7EA14()
    {
        Y = 0x1E;
        _n = _z = Y;
        if (Y != 0) { At_7EA1E(); return; }
        At_7EA18(); return;
    }

    private void At_7EA18()
    {
        Y = 0x1E;
        _n = _z = Y;
        if (Y != 0) { At_7EA24(); return; }
        At_7EA1C(); return;
    }

    private void At_7EA1C()
    {
        Y = 0x1F;
        _n = _z = Y;
        At_7EA1E(); return;
    }

    private void At_7EA1E()
    {
        A = R[(byte)(0x30 + X)];
        C = A >= 0x90;
        _n = _z = (byte)(A - 0x90);
        if (A < 0x90) { At_7EA31(); return; }
        At_7EA24(); return;
    }

    private void At_7EA24()
    {
        A = X;
        C = false;
        Add(0x07);
        X = A;
        _n = _z = X;
        From(0xEA2B); GenericCollisionTestWithLevelObjects_7EAE8(); if (_to != 0xEA2B) return;
        From(0xEA2E); Go(0x850C); if (_to != 0xEA2E) return;
        X = R[0x10];
        _n = _z = X;
        At_7EA31(); return;
    }

    private void At_7EA31()
    {
        Back();
        return;
    }

    private void At_7EA32()
    {
        Y = R[(byte)(0xA1 + X)];
        A = Read(0x6E41 + Y);
        A &= 0x0F;
        R[0x09] = A;
        X++;
        A = R[(byte)(0xA7 + X)];
        A &= 0xF0;
        R[(byte)(0xA7 + X)] = A;
        A = 0x15;
        C = false;
        Add(R[0x09]);
        R[0x00] = A;
        A = 0x00;
        _n = _z = A;
        R[0x01] = A;
        From(0xEA4F); At_7E1BE(); if (_to != 0xEA4F) return;
        A = 0x14;
        C = false;
        Add(R[0x09]);
        R[0x00] = A;
        A = 0x00;
        _n = _z = A;
        R[0x01] = A;
        From(0xEA5D); At_7E1BE(); if (_to != 0xEA5D) return;
        A = R[0x02];
        C = true;
        SubOnly(0x10);
        R[0x44B] = A;
        A = R[0x0E];
        R[0xDA] = A;
        A = R[0x0F];
        R[0xDB] = A;
        A = 0x01;
        Y = R[(byte)(0x70 + X)];
        if (Y >= 0x80) goto LEA75;
        A = (byte)(A >> 1);
    LEA75:
        C = false;
        AddOnly(0x10);
        C = false;
        Add(R[0x09]);
        R[0x00] = A;
        Push(A);
        A = 0x00;
        _n = _z = A;
        R[0x01] = A;
        From(0xEA84); At_7E1BE(); if (_to != 0xEA84) return;
        A = Pull();
        C = false;
        Add(0x02);
        R[0x00] = A;
        A = 0x00;
        _n = _z = A;
        R[0x01] = A;
        From(0xEA91); At_7E1BE(); if (_to != 0xEA91) return;
        X--;
        A = R[0x0E];
        R[0xDC] = A;
        A = R[0x0F];
        R[0xDD] = A;
        A = R[0x03];
        _n = _z = A;
        R[0xD9] = A;
        Back();
        return;
    }

    private void GenericCollisionTestWithLevelObjects_7EAE8()
    {
        R[0x0C] = Y;
        A = R[(byte)(0x4D + X)];
        C = false;
        Add(Read(0xEAA0 + Y));
        R[0x0E] = A;
        A = R[(byte)(0x3B + X)];
        AddOnly(0x00);
        C = A >= 0x04;
        if (A >= 0x04) goto LEB1D;
        Y = A;
        A = R[0x0E];
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = false;
        AddOnly(Read(0xEAE0 + Y));
        R[0x0E] = A;
        A = Read(0xEAE4 + Y);
        R[0x0F] = A;
        Y = R[0x0C];
        A = R[(byte)(0x29 + X)];
        C = false;
        Add(Read(0xEAC0 + Y));
        A &= 0xF0;
        R[0x02] = A;
        Y = A;
        C = Y >= 0xD0;
        if (Y < 0xD0) goto LEB20;
    LEB1D:
        A = 0x40;
        T = Read(0x0EB1);
        _n = T;
        _z = (byte)(T & A);
        V = (T & 0x40) != 0;
        goto LEB22;
    LEB20:
        A = Read(Word(0x0E) + Y);
        _n = _z = A;
    LEB22:
        R[0x03] = A;
        Back();
        return;
    }

    private void At_7EBEF()
    {
        Back();
        return;
    }

    private void LinksDisplayRoutine_7EBF0()
    {
        A = R[0x48D];
        _n = _z = A;
        if (A != 0) { At_7EBEF(); return; }
        X = 0x00;
        R[0x11] = X;
        A = 0x08;
        R[0x90] = A;
        Y = 0x00;
        _n = _z = Y;
        From(0xEC01); At_7F27D(); if (_to != 0xEC01) return;
        At_7EC02(); return;
    }

    private void At_7EC02()
    {
        goto LEC02;
    LEBB8:
        A = R[0xC8];
        A &= 0x06;
        _n = _z = A;
        if (A != 0) { At_7EBEF(); return; }
        A = R[0x12];
        A &= 0x38;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        Y = A;
        A = R[0x29];
        Add(0x08);
        Add(Read(0xEBB0 + Y));
        R[0x208] = A;
        A = R[0xCC];
        AddOnly(0x0C);
        R[0x20B] = A;
        A = R[0x12];
        A &= 0x04;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        Add(0x68);
        R[0x209] = A;
        Y = 0x01;
        A = R[0x50C];
        _n = _z = A;
        if (A == 0) goto LEBEC;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        A &= 0x03;
        Y = A;
        _n = _z = Y;
    LEBEC:
        R[0x20A] = Y;
        At_7EBEF(); return;
    LEC02:
        X = R[0x11];
        A = R[(byte)(0x29 + X)];
        C = X >= 0x00;
        if (X != 0x00) goto LEC17;
        Y = R[0x479];
        if (Y == 0) goto LEC17;
        Y = R[(byte)(0x80 + X)];
        C = Y >= 0x06;
        if (Y != 0x06) goto LEC17;
        Sub(0x04);
    LEC17:
        R[0x00] = A;
        A = 0xF8;
        R[0x480 + X] = A;
        A = R[0x13];
        if (A != 0) goto LEBB8;
        A = R[0x752];
        if (A == 0) goto LEC40;
        A = R[0x29];
        if (A < 0x80) goto LEC40;
        A = R[0x70];
        if (A == 0) goto LEC40;
        A = R[0x12];
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A &= 0x07;
        Y = A;
        A = R[0x00];
        C = true;
        Sub(Read(0xEBB0 + Y));
        R[0x00] = A;
    LEC40:
        Y = R[(byte)(0x90 + X)];
        A = R[(byte)(0x80 + X)];
        X = A;
        A = Read(0xEB97 + X);
        X = A;
        A = R[0xC8];
        A &= 0xC0;
        if (A != 0) goto LEC62;
        A = R[0x752];
        Push(A);
        A = R[0x70E];
        _n = _z = A;
        if (A != 0) goto LEC5B;
        R[0x752] = A;
    LEC5B:
        From(0xEC5D); SwordSlashDisplayMaybe_7ED7A(); if (_to != 0xEC5D) return;
        A = Pull();
        R[0x752] = A;
    LEC62:
        A = R[0xC8];
        A &= 0x30;
        _n = _z = A;
        if (A != 0) goto LEC6B;
        From(0xEC6A); SwordSlashDisplayMaybe_7ED7A(); if (_to != 0xEC6A) return;
    LEC6B:
        Y = 0x14;
    LEC6D:
        A = R[0x209 + Y];
        if (A != 0xF5) goto LEC79;
        A = 0xF8;
        R[0x208 + Y] = A;
    LEC79:
        Y--;
        Y--;
        Y--;
        Y--;
        if (Y < 0x80) goto LEC6D;
        X = R[0x11];
        Y = R[(byte)(0x90 + X)];
        A = R[0x203 + Y];
        R[(byte)(0x15 + X)] = A;
        A = R[(byte)(0x80 + X)];
        if (A != 0x0B) goto LEC96;
        A = 0x40;
        R[0x20A + Y] = A;
        R[0x216 + Y] = A;
    LEC96:
        Push(A);
        A = R[(byte)(0x9F + X)];
        X = A;
        X--;
        A = Pull();
        if (A != 0x05) goto LECD0;
        A = 0x32;
        R[0x219 + Y] = A;
        X = R[0x11];
        A = R[(byte)(0x29 + X)];
        R[0x218 + Y] = A;
    LECAC:
        A = R[(byte)(0xCC + X)];
        Push(A);
        A = R[(byte)(0x9F + X)];
        X = A;
        A = Pull();
        C = false;
        AddOnly(0x0C);
        C = false;
        Add(Read(0xEBAB + X));
        _n = _z = A;
        R[0x21B + Y] = A;
        Push(Flags);
        X--;
        if (X == 0) goto LECC5;
        A = Pull();
        A ^= 0x01;
        Push(A);
    LECC5:
        Flags = Pull();
        if (!C) goto LECCD;
        A = 0xF8;
        R[0x218 + Y] = A;
    LECCD:
        goto LED67;
    LECD0:;
        if (A != 0x07) goto LECE6;
        A = 0x54;
        R[0x219 + Y] = A;
        X = R[0x11];
        A = R[(byte)(0x29 + X)];
        C = false;
        AddOnly(0x10);
        R[0x218 + Y] = A;
        goto LECAC;
    LECE6:
        C = A >= 0x08;
        _n = _z = (byte)(A - 0x08);
        if (A != 0x08) goto LED02;
        At_7ECEA(); return;
    LED02:
        X = R[0x11];
        A = R[(byte)(0x80 + X)];
        C = A >= 0x09;
        _n = _z = (byte)(A - 0x09);
        if (A != 0x09) goto LED1B;
        From(0xED0C); At_7ECEA(); if (_to != 0xED0C) return;
        C = false;
        AddOnly(0x25);
        R[0x480 + X] = A;
        A = R[(byte)(0xCC + X)];
        C = false;
        Add(0x10);
        R[0x47E + X] = A;
    LED1B:
        A = R[0x80];
        C = A >= 0x0C;
        _n = _z = (byte)(A - 0x0C);
        if (A < 0x0C) goto LED66;
        A = R[0x49D];
        A = (byte)(A << 1);
        Y = A;
        A = Read(0xEE7F + Y);
        R[0x221] = A;
        A = Read(0xEE80 + Y);
        R[0x225] = A;
        A = R[0x29];
        C = true;
        SubOnly(0x10);
        R[0x220] = A;
        R[0x224] = A;
        A = R[0xCC];
        C = false;
        Add(0x08);
        R[0x223] = A;
        Add(0x08);
        R[0x227] = A;
        A = 0x01;
        R[0x222] = A;
        A = 0x41;
        R[0x226] = A;
        Y = R[0x49D];
        C = Y >= 0x10;
        _n = _z = (byte)(Y - 0x10);
        if (Y < 0x10) goto LED66;
        A = Read(0xF0FC + Y);
        R[0x222] = A;
        A |= 0x40;
        _n = _z = A;
        R[0x226] = A;
    LED66:
        Back();
        return;
    LED67:
        X = R[0x11];
        A = R[0x218 + Y];
        R[0x480 + X] = A;
        A = R[0x21B + Y];
        R[0x47E + X] = A;
        goto LED02;
    }

    private void At_7ECEA()
    {
        X = R[0x11];
        A = R[(byte)(0x15 + X)];
        Y = R[(byte)(0x9F + X)];
        C = false;
        AddOnly(Read(0xEBAD + Y));
        R[0x47E + X] = A;
        Y = R[(byte)(0x90 + X)];
        A = R[(byte)(0x29 + X)];
        C = true;
        Sub(0x04);
        _n = _z = A;
        R[0x480 + X] = A;
        Back();
        return;
    }

    private void SwordSlashDisplayMaybe_7ED7A()
    {
        R[0x08] = Y;
        R[0x09] = X;
        A = Read(0xEB25 + X);
        R[0x201 + Y] = A;
        A = Read(0xEB26 + X);
        R[0x205 + Y] = A;
        A = Read(0xEB27 + X);
        R[0x209 + Y] = A;
        A = 0x00;
        R[0x01] = A;
        X = R[0x11];
        A = R[(byte)(0xC8 + X)];
        R[0x0B] = A;
        A = R[(byte)(0xCC + X)];
        Push(A);
        A = R[(byte)(0x9F + X)];
        Y = R[(byte)(0x80 + X)];
        X = A;
        A = Pull();
        if (Y != 0x04) goto LEDC1;
        C = false;
        Add(Read(0xED77 + X));
        Push(A);
        R[0xD9] = X;
        X = 0x00;
        Y = 0x00;
        _n = _z = Y;
        From(0xEDB4); At_7F2D3(); if (_to != 0xEDB4) return;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        R[0xD9]--;
        if (R[0xD9] != 0) goto LEDBE;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
    LEDBE:
        R[0x0B] = A;
        A = Pull();
    LEDC1:
        R[0x02] = A;
        X = R[0x11];
        A = R[(byte)(0x9F + X)];
        X = R[0x09];
        Y = R[0x08];
        A = (byte)(A >> 1);
        if (A != 0) goto LEDE7;
        R[0x0B] = (byte)(R[0x0B] << 1);
        A = Read(0xEB25 + X);
        R[0x209 + Y] = A;
        A = Read(0xEB27 + X);
        R[0x201 + Y] = A;
        A = R[0x02];
        C = false;
        AddOnly(0x08);
        R[0x02] = A;
        A = 0x40;
        R[0x01] = A;
    LEDE7:
        X = R[0x11];
        A = R[0x50C + X];
        if (A == 0) goto LEDF1;
        A = (byte)(A >> 1);
        A &= 0x03;
    LEDF1:
        A |= R[0x01];
        A |= Read(0x0752 + X);
        X = R[0xB5];
        X--;
        if (X == 0) goto LEDFD;
        A |= 0x20;
    LEDFD:
        R[0x202 + Y] = A;
        R[0x206 + Y] = A;
        R[0x20A + Y] = A;
        R[0x20E + Y] = A;
        A = R[0x00];
        R[0x200 + Y] = A;
        R[0x204 + Y] = A;
        R[0x208 + Y] = A;
        C = false;
        AddOnly(0x10);
        R[0x00] = A;
        A = 0x08;
        R[0x0A] = A;
        X = 0x03;
    LEE1F:
        A = R[0x0A];
        A &= R[0x0B];
        if (A == 0) goto LEE2A;
        A = 0xF8;
        R[0x200 + Y] = A;
    LEE2A:
        Y++;
        Y++;
        Y++;
        Y++;
        R[0x0A] = (byte)(R[0x0A] >> 1);
        X--;
        if (X != 0) goto LEE1F;
        Y = R[0x08];
        X = R[0x09];
        A = R[0x02];
        R[0x203 + Y] = A;
        C = false;
        AddOnly(0x08);
        R[0x207 + Y] = A;
        C = false;
        AddOnly(0x08);
        R[0x20B + Y] = A;
        X++;
        X++;
        X++;
        A = Y;
        C = false;
        Add(0x0C);
        Y = A;
        _n = _z = Y;
        Back();
        return;
    }

    private void At_7EF03()
    {
        From(0xEF05); At_7F216(); if (_to != 0xEF05) return;
        At_7EF06(); return;
    }

    private void At_7EF06()
    {
        X = R[0x10];
        _n = _z = X;
        At_7EF08(); return;
    }

    private void At_7EF08()
    {
        A = R[0x1FE + Y];
        A |= 0x40;
        _n = _z = A;
        R[0x1FE + Y] = A;
        Back();
        return;
    }

    private void Display_7EF11()
    {
        A = R[0x40E + X];
        if (A == 0) goto LEF19;
        R[0x40E + X]--;
    LEF19:
        A = R[(byte)(0x2A + X)];
        R[0x00] = A;
        A = R[0xCD];
        R[0x01] = A;
        A = R[(byte)(0x60 + X)];
        R[0x02] = A;
        A = 0x00;
        R[0x03] = A;
        A = R[(byte)(0xA1 + X)];
        Y = A;
        A = Read(0x6DD5 + Y);
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        R[0x03] = (byte)(R[0x03] << 1 | (C ? 1 : 0));
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        R[0x03] = (byte)(R[0x03] << 1 | (C ? 1 : 0));
        A = Y;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Y = A;
        A = Read(0x6E65 + Y);
        R[0x0E] = A;
        A = Read(0x6E66 + Y);
        R[0x0F] = A;
        Y = R[(byte)(0x91 + X)];
        _n = _z = Y;
        Go(Word(0x0E));
        return;
    }

    private void EnemyRoutines2Elevator_7EF47()
    {
        X = 0x06;
        _n = _z = X;
        From(0xEF4B); At_7F216(); if (_to != 0xEF4B) return;
        X--;
        X--;
        Y++;
        Y++;
        Y++;
        Y++;
        A = R[0x00];
        C = false;
        Add(0x18);
        _n = _z = A;
        R[0x00] = A;
        From(0xEF5B); At_7F216(); if (_to != 0xEF5B) return;
        A = R[0x00];
        C = true;
        SubOnly(0x10);
        R[0x200 + Y] = A;
        C = true;
        SubOnly(0x28);
        R[0x1F4 + Y] = A;
        A = R[0x01];
        C = false;
        Add(0x10);
        R[0x1F7 + Y] = A;
        R[0x203 + Y] = A;
        X = 0xAC;
        A = R[0xC9];
        A &= 0x02;
        if (A == 0) goto LEF7F;
        X = 0xF5;
    LEF7F:
        A = X;
        R[0x1F5 + Y] = A;
        R[0x201 + Y] = A;
        A = 0x01;
        R[0x1F6 + Y] = A;
        R[0x202 + Y] = A;
        X = R[0x10];
        _n = _z = X;
        Back();
        return;
    }

    private void EnemyRoutines2BotAndBit_7EF91()
    {
        A = 0x02;
        R[0x02] = A;
        A = R[(byte)(0x81 + X)];
        X = 0x26;
        C = A >= 0x00;
        _n = _z = (byte)(A - 0x00);
        if (A == 0x00) goto LEF9F;
        X++;
        X++;
        _n = _z = X;
    LEF9F:
        From(0xEFA1); At_7F216(); if (_to != 0xEFA1) return;
        A = Y;
        X = A;
        Y = R[0x10];
        A = R[0x0AF + Y];
        if (A == 0) goto LEFB7;
        A = R[0x12];
        A &= 0x04;
        if (A != 0) goto LEFB7;
        R[0x1FB + X]++;
        R[0x1FF + X]--;
    LEFB7:
        A = R[0x1FA + X];
        A |= 0x40;
        R[0x1FE + X] = A;
        X = R[0x10];
        _n = _z = X;
        Back();
        return;
    }

    private void EnemyRoutines2Myu_7EFC2()
    {
        A = 0x02;
        R[0x02] = A;
        A = R[(byte)(0x81 + X)];
        X = 0x2A;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        _n = _z = A;
        if (A == 0) goto LEFCF;
        X++;
        X++;
        _n = _z = X;
    LEFCF:
        At_7EF03();
        return;
    }

    private void EnemyRoutines2Unknown_7EFD2()
    {
        A = 0x02;
        R[0x02] = A;
        A = R[(byte)(0xAF + X)];
        X = 0x20;
        C = A >= 0x00;
        _n = _z = (byte)(A - 0x00);
        if (A == 0x00) goto LEFE6;
        X = 0x22;
        C = A >= 0x08;
        _n = _z = (byte)(A - 0x08);
        if (A < 0x08) goto LEFE6;
        X = 0x24;
        _n = _z = X;
    LEFE6:
        At_7F0C6();
        return;
    }

    private void EnemyRoutines2Moa_7EFF2()
    {
        A = 0x01;
        R[0x02] = A;
        A = R[(byte)(0x71 + X)];
        if (A < 0x80) goto LEFFC;
        R[0x02]++;
    LEFFC:
        X = 0x1E;
        A = R[0x12];
        A &= 0x10;
        _n = _z = A;
        if (A != 0) goto LF00A;
        A = R[0x03];
        A |= 0x80;
        _n = _z = A;
        R[0x03] = A;
    LF00A:
        From(0xF00C); At_7F216(); if (_to != 0xF00C) return;
        X = R[0x10];
        Y = R[(byte)(0x91 + X)];
        A = R[(byte)(0x71 + X)];
        if (A < 0x80) goto LF017;
        A ^= 0xFF;
    LF017:
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        X = A;
        A = R[0x207 + Y];
        C = true;
        Sub(Read(0xEFE9 + X));
        R[0x207 + Y] = A;
        X = R[0x10];
        _n = _z = X;
        Back();
        return;
    }

    private void EnemyRoutines2Deeler_7F027()
    {
        A = R[0x03];
        Y = R[(byte)(0xAF + X)];
        if (Y != 0) goto LF02F;
        A |= 0x80;
    LF02F:
        _n = (byte)(Y - 0x00);
        if (_n < 0x80) goto LF037;
        R[0x00]++;
        R[0x00]++;
    LF037:
        R[0x03] = A;
        Y = R[(byte)(0x91 + X)];
        A = R[0x12];
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        A &= 0x01;
        X = A;
        X++;
        R[0x02] = X;
        X = 0x10;
        _n = _z = X;
        From(0xF04A); At_7F0C6(); if (_to != 0xF04A) return;
        A = R[0xC9];
        A &= 0x0C;
        _n = _z = A;
        if (A != 0) goto LF0A7;
        A = R[(byte)(0xAF + X)];
        _n = _z = A;
        if (A >= 0x80) goto LF0A7;
        Y = R[(byte)(0x91 + X)];
        A = R[(byte)(0x2A + X)];
        C = true;
        Sub(R[0x5DD]);
        _n = _z = A;
        if (A == 0) goto LF0A7;
        Y = 0xFF;
    LF061:
        Y++;
        C = true;
        SubOnly(0x03);
        if (A < 0x80) goto LF061;
        R[0x00] = Y;
        Y = R[(byte)(0x91 + X)];
        A = R[0x12];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        A = R[0x00];
        if (!C) goto LF074;
        A = 0x00;
    LF074:
        A = (byte)(A >> 1);
        C = false;
        Add(R[0x5DD]);
        R[0x208 + Y] = A;
        Add(R[0x00]);
        R[0x20C + Y] = A;
        Add(R[0x00]);
        R[0x210 + Y] = A;
        A = R[0xCD];
        R[0x20B + Y] = A;
        R[0x20F + Y] = A;
        R[0x213 + Y] = A;
        A = 0x01;
        R[0x20A + Y] = A;
        R[0x20E + Y] = A;
        R[0x212 + Y] = A;
        A = 0xBE;
        _n = _z = A;
        R[0x209 + Y] = A;
        R[0x20D + Y] = A;
        R[0x211 + Y] = A;
    LF0A7:
        Back();
        return;
    }

    private void EnemyRoutines2Octorok_7F0A8()
    {
        A = R[0x00];
        C = A >= 0xB5;
        if (A < 0xB5) goto LF0B5;
        A = R[0x03];
        A |= R[0x753];
        R[0x03] = A;
    LF0B5:
        A = 0x12;
        _n = _z = A;
        if (A != 0) { At_7F0BB(); return; }
        EnemyRoutines2BagoBago_7F0B9(); return;
    }

    private void EnemyRoutines2BagoBago_7F0B9()
    {
        A = 0x0C;
        _n = _z = A;
        At_7F0BB(); return;
    }

    private void At_7F0BB()
    {
        R[0x05] = A;
        A = R[0x12];
        A &= 0x08;
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        Add(R[0x05]);
        X = A;
        _n = _z = X;
        At_7F0C6(); return;
    }

    private void At_7F0C6()
    {
        From(0xF0C8); At_7F216(); if (_to != 0xF0C8) return;
        X = R[0x10];
        _n = _z = X;
        Back();
        return;
    }

    private void At_7F0CC()
    {
        R[0x05] = A;
        A = R[0x12];
        A &= 0x08;
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        Add(R[0x05]);
        X = A;
        _n = _z = X;
        At_7F0D7(); return;
    }

    private void At_7F0D7()
    {
        From(0xF0D9); At_7F1F4(); if (_to != 0xF0D9) return;
        X = R[0x10];
        _n = _z = X;
        Back();
        return;
    }

    private void EnemyRoutines2Fairy_7F0DD()
    {
        A = R[0xC9];
        A &= 0x08;
        _n = _z = A;
        if (A != 0) goto LF10B;
        A = R[0x12];
        A &= 0x38;
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        X = A;
        A = R[0x00];
        Add(0x08);
        AddOnly(Read(0xEBB0 + X));
        R[0x200 + Y] = A;
        X = R[0x10];
        A = R[0x01];
        R[0x203 + Y] = A;
        A = 0x01;
        R[0x202 + Y] = A;
        A = R[0x12];
        A &= 0x04;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        Add(0x68);
        _n = _z = A;
        R[0x201 + Y] = A;
    LF10B:
        Back();
        return;
    }

    private void EnemyRoutines2RedJar_7F112()
    {
        A = 0x02;
        R[0x02] = A;
        A = R[(byte)(0xAF + X)];
        A &= 0x7F;
        X = A;
        Push(A);
        if (X < 0x10) goto LF125;
        A = Read(0xF0FC + X);
        R[0x03] = A;
    LF125:
        A = Pull();
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Add(0x2E);
        X = A;
        _n = _z = X;
        From(0xF12C); At_7F0C6(); if (_to != 0xF12C) return;
        A = R[0x1FD + Y];
        C = A >= 0xF5;
        _n = _z = (byte)(A - 0xF5);
        if (A != 0xF5) goto LF137;
        R[0x1FC + Y] = A;
    LF137:
        At_7EF08();
        return;
    }

    private void EnemyRoutines2LockedDoor_7F13A()
    {
        A = R[0xC9];
        A &= 0x08;
        _n = _z = A;
        if (A != 0) goto LF17D;
        R[0x00]--;
        A = R[0x00];
        C = false;
        Add(0x10);
        R[0x200 + Y] = A;
        AddOnly(0x10);
        C = true;
        SubOnly(R[(byte)(0xAF + X)]);
        R[0x204 + Y] = A;
        A = R[0x00];
        C = false;
        Add(R[(byte)(0xAF + X)]);
        R[0x208 + Y] = A;
        A = R[0x01];
        R[0x203 + Y] = A;
        R[0x207 + Y] = A;
        R[0x20B + Y] = A;
        A = 0x76;
        R[0x201 + Y] = A;
        A = 0x74;
        R[0x205 + Y] = A;
        R[0x209 + Y] = A;
        A = 0x01;
        _n = _z = A;
        R[0x202 + Y] = A;
        R[0x206 + Y] = A;
        R[0x20A + Y] = A;
    LF17D:
        Back();
        return;
    }

    private void EnemyRoutines2AcheAndAcheman_7F17E()
    {
        A = R[(byte)(0xA1 + X)];
        C = A >= 0x0A;
        if (A != 0x0A) goto LF188;
        A = R[(byte)(0xAF + X)];
        if (A != 0) goto LF1AD;
    LF188:
        A = R[0x03];
        A |= 0x80;
        R[0x03] = A;
        A = 0x02;
        R[0x02] = A;
        A = R[(byte)(0x81 + X)];
        X = 0x16;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        _n = _z = A;
        if (A == 0) goto LF1A7;
        A = R[0x03];
        A &= 0x0F;
        R[0x03] = A;
        A = 0x16;
        _n = _z = A;
        From(0xF1A3); At_7F0BB(); if (_to != 0xF1A3) return;
        At_7EF08();
        return;
    LF1A7:
        From(0xF1A9); At_7F0C6(); if (_to != 0xF1A9) return;
        At_7EF08();
        return;
    LF1AD:
        X = 0x1A;
        _n = _z = X;
        From(0xF1B1); At_7F216(); if (_to != 0xF1B1) return;
        At_7F0C6();
        return;
    }

    private void At_7F1B5()
    {
        A |= R[0x03];
        R[0x09] = Y;
        R[0x08] = X;
        X = R[0x10];
        Y = R[0x40E + X];
        if (Y == 0) goto LF1CC;
        A &= 0xFC;
        R[0x04] = A;
        A = Y;
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        A &= 0x03;
        A |= R[0x04];
    LF1CC:
        Y = R[0x09];
        R[0x202 + Y] = A;
        R[0x206 + Y] = A;
        X = R[0x08];
        _n = _z = X;
        Back();
        return;
    }

    private void At_7F1D7()
    {
        A = 0x08;
        R[0x0A] = A;
    LF1DB:
        A = R[0x0A];
        A &= R[0xC9];
        if (A == 0) goto LF1E6;
        A = 0xF8;
        R[0x200 + Y] = A;
    LF1E6:
        Y++;
        Y++;
        Y++;
        Y++;
        C = (R[0x0A] & 1) != 0;
        R[0x0A] = (byte)(R[0x0A] >> 1);
        X--;
        if (X != 0) goto LF1DB;
        X = R[0x08];
        Y = R[0x09];
        _n = _z = Y;
        Back();
        return;
    }

    private void At_7F1F4()
    {
        A = R[0x02];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        A = Read(0x6ED4 + X);
        if (!C) goto LF209;
        R[0x205 + Y] = A;
        A = Read(0x6ED5 + X);
        R[0x201 + Y] = A;
        A = 0x40;
        _n = _z = A;
        if (A != 0) goto LF214;
    LF209:
        R[0x201 + Y] = A;
        A = Read(0x6ED5 + X);
        R[0x205 + Y] = A;
        A = 0x00;
        _n = _z = A;
    LF214:
        if (_n < 0x80) { At_7F236(); return; }
        At_7F216(); return;
    }

    private void At_7F216()
    {
        A = R[0x02];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        A = Read(0xEE51 + X);
        if (!C) goto LF22B;
        R[0x205 + Y] = A;
        A = Read(0xEE52 + X);
        R[0x201 + Y] = A;
        A = 0x40;
        _n = _z = A;
        if (A != 0) { At_7F236(); return; }
    LF22B:
        R[0x201 + Y] = A;
        A = Read(0xEE52 + X);
        R[0x205 + Y] = A;
        A = 0x00;
        _n = _z = A;
        At_7F236(); return;
    }

    private void At_7F236()
    {
        Push(A);
        A = 0x01;
        R[0x0F] = A;
        A = Pull();
        _n = _z = A;
        From(0xF23E); At_7F1B5(); if (_to != 0xF23E) return;
        A = R[0xC9];
        A &= 0xF0;
        if (A != 0) goto LF25D;
        A = R[0x00];
        R[0x200 + Y] = A;
        R[0x204 + Y] = A;
        X = 0x02;
        _n = _z = X;
        From(0xF251); At_7F1D7(); if (_to != 0xF251) return;
        A = R[0x01];
        R[0x203 + Y] = A;
        C = false;
        AddOnly(0x08);
        R[0x207 + Y] = A;
    LF25D:
        A = R[0x00];
        C = false;
        AddOnly(0x10);
        R[0x00] = A;
        A = Y;
        C = false;
        Add(0x08);
        Y = A;
        X++;
        X++;
        _n = _z = X;
        Back();
        return;
    }

    private void At_7F27D()
    {
        R[0x00] = Y;
        A = 0x00;
        R[0x0C8 + Y] = A;
        Y = 0x03;
    LF286:
        A = R[(byte)(0x4D + X)];
        C = false;
        Add(Read(0xF274 + Y));
        R[0x0E] = A;
        A = R[(byte)(0x3B + X)];
        AddOnly(0x00);
        R[0x0F] = A;
        A = R[0x0E];
        C = A >= R[0x72C];
        A = R[0x0F];
        SubOnly(R[0x72A]);
        if (A == 0) goto LF2AF;
        R[0x01] = Y;
        A = Read(0xF270 + Y);
        Y = R[0x00];
        A |= R[0x0C8 + Y];
        R[0x0C8 + Y] = A;
        Y = R[0x01];
    LF2AF:
        Y--;
        if (Y < 0x80) goto LF286;
        Y = R[0x00];
        A = R[(byte)(0x29 + X)];
        C = false;
        Add(0x10);
        A = R[(byte)(0x19 + X)];
        AddOnly(0x00);
        if (A == 0x01) goto LF2C9;
        A = 0xF0;
        A |= R[0x0C8 + Y];
        R[0x0C8 + Y] = A;
    LF2C9:
        A = R[(byte)(0x4D + X)];
        C = true;
        Sub(R[0x72C]);
        _n = _z = A;
        R[0x0CC + Y] = A;
        Back();
        return;
    }

    private void At_7F2D3()
    {
        A = 0x00;
        R[0x02] = A;
        Y = 0x07;
    LF2D9:
        A = R[(byte)(0x4D + X)];
        C = false;
        Add(Read(0xF274 + Y));
        R[0x0E] = A;
        A = R[(byte)(0x3B + X)];
        AddOnly(0x00);
        R[0x0F] = A;
        A = R[0x0E];
        C = A >= R[0x72C];
        A = R[0x0F];
        Sub(R[0x72A]);
        if (A == 0) goto LF2FA;
        A = R[0x02];
        A |= Read(0xF26C + Y);
        R[0x02] = A;
    LF2FA:
        Y--;
        if (Y < 0x80) goto LF2D9;
        A = R[0x02];
        _n = _z = A;
        Back();
        return;
    }

    private void At_7FD82()
    {
        A = R[0x720];
        A = (byte)(A >> 1);
        X = A;
        A = R[0x71E];
        A &= 0x1F;
        C = true;
        SubOnly(Read(0xFD80 + X));
        A = (byte)(A >> 1);
        A = (byte)(A >> 1);
        C = false;
        AddOnly(0xC0);
        R[0x01] = A;
        A = R[0x71D];
        A |= 0x03;
        R[0x00] = A;
        X = 0x00;
        R[0x7AE] = X;
    LFDA3:
        A = Read(0x2002);
        A = R[0x00];
        Write(0x2006, A);
        A = R[0x01];
        C = false;
        Add(0x08);
        Write(0x2006, A);
        R[0x01] = A;
        A = R[0x471 + X];
        Write(0x2007, A);
        A = 0x00;
        R[0x471 + X] = A;
        X++;
        C = X >= 0x07;
        if (X < 0x07) goto LFDA3;
        A = 0xFF;
        _n = _z = A;
        R[0x3A3] = Y;
        Back();
        return;
    }

    private void At_7FE76()
    {
        From(0xFE78); At_7D15C(); if (_to != 0xFE78) return;
        From(0xFE7B);
        PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385();
        return;
    }

    private void Code54FlashTextQUITRedAndWhite_7FE87()
    {
        A = R[0x7B0];
        if (A == 0) goto LFEA6;
        R[0x7B0]--;
        Push(A);
        X = 0x04;
    LFE92:
        A = Read(0xFE82 + X);
        R[0x302 + X] = A;
        X--;
        if (X < 0x80) goto LFE92;
        A = Pull();
        A &= 0x04;
        _n = _z = A;
        if (A == 0) goto LFEA5;
        A = 0xFF;
        _n = _z = A;
        R[0x305] = A;
    LFEA5:
        Back();
        return;
    LFEA6:
        R[0x738]++;
        _n = _z = R[0x738];
        Back();
        return;
    }

    private void At_7FED0()
    {
        From(0xFED2); SwapToSavedPRG_7FFC9(); if (_to != 0xFED2) return;
    LFED3:
        R[0x01] = X;
        A = R[0x464 + X];
        A &= 0xC0;
        R[0x03] = A;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        _c = (A & 0x80) != 0;
        A = (byte)(A << 1 | (C ? 1 : 0));
        C = _c;
        A = (byte)(A << 1 | (C ? 1 : 0));
        A = (byte)(A << 1);
        Y = A;
        A = Read(0x8500 + Y);
        R[0x0E] = A;
        A = Read(0x8501 + Y);
        R[0x0F] = A;
        A = R[0x464 + X];
        A &= 0x3F;
        A = (byte)(A << 1);
        A = (byte)(A << 1);
        R[0x02] = A;
        A = R[0x740];
        A &= 0x01;
        A ^= 0x01;
        C = (A & 0x80) != 0;
        A = (byte)(A << 1);
        Add(R[0x02]);
        Y = A;
        X = R[0x00];
        A = Read(Word(0x0E) + Y);
        R[0x3A7 + X] = A;
        Y++;
        A = Read(Word(0x0E) + Y);
        R[0x3A8 + X] = A;
        Y = R[0x04];
        A = R[0x05];
        if (A != 0) goto LFF20;
        A = R[0x01];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        if (C) goto LFF30;
        _c = (R[0x03] & 0x80) != 0;
        R[0x03] = (byte)(R[0x03] << 1 | (C ? 1 : 0));
        C = _c;
        _c = (R[0x03] & 0x80) != 0;
        R[0x03] = (byte)(R[0x03] << 1 | (C ? 1 : 0));
        C = _c;
        R[0x03] = (byte)(R[0x03] << 1 | (C ? 1 : 0));
        goto LFF36;
    LFF20:
        A = R[0x01];
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        if (C) goto LFF34;
        R[0x03] = (byte)(R[0x03] >> 1);
        R[0x03] = (byte)(R[0x03] >> 1);
        R[0x03] = (byte)(R[0x03] >> 1);
        R[0x03] = (byte)(R[0x03] >> 1);
        goto LFF36;
    LFF30:
        R[0x03] = (byte)(R[0x03] >> 1);
        R[0x03] = (byte)(R[0x03] >> 1);
    LFF34:
        R[0x04]++;
    LFF36:
        A = R[0x471 + Y];
        A |= R[0x03];
        R[0x471 + Y] = A;
        R[0x00]++;
        R[0x00]++;
        X = R[0x01];
        X++;
        C = X >= 0x0D;
        _n = _z = (byte)(X - 0x0D);
        if (X < 0x0D) goto LFED3;
        SwapToPRG0_7FFC5();
        return;
    }

    private void Reset_7FF70()
    {
        goto LFF70;
    LC000:
        A = 0x00;
        Write(0x2001, A);
        Write(0x2000, A);
        A = 0x05;
        _n = _z = A;
        From(0xC00C); SwapPRG_7FFCC(); if (_to != 0xC00C) return;
        From(0xC00F); Go(0xA6A0); if (_to != 0xC00F) return;
    LC010:
        A = R[0x736];
        if (A == 0x08) goto LC01B;
        if (A != 0x14) goto LC010;
    LC01B:
        A = R[0x76C];
        C = A >= 0x01;
        if (A != 0x01) goto LC010;
        A = 0x40;
        _n = _z = A;
        R[0x100] = A;
        From(0xC029); LoadPlace(); if (_to != 0xC029) return;
        A = 0xC0;
        R[0x100] = A;
        goto LC010;
    LFF70:;
        X = 0x00;
        Write(0x2000, X);
        X++;
    LFF78:
        A = Read(0x2002);
        if (A < 0x80) goto LFF78;
        X--;
        if (X == 0) goto LFF78;
        S = X;
        Write(0x8000, X);
        Write(0xA000, X);
        Write(0xC000, X);
        Write(0xE000, X);
        A = 0x0F;
        _n = _z = A;
        From(0xFF91); ConfigureMMC1_7FF9D(); if (_to != 0xFF91) return;
        From(0xFF94); SwapCHR_7FFB1(); if (_to != 0xFF94) return;
        A = 0x07;
        _n = _z = A;
        From(0xFF99); SwapPRG_7FFCC(); if (_to != 0xFF99) return;
        goto LC000;
    }

    private void ConfigureMMC1_7FF9D()
    {
        Write(0x8000, A);
        A = (byte)(A >> 1);
        Write(0x8000, A);
        A = (byte)(A >> 1);
        Write(0x8000, A);
        A = (byte)(A >> 1);
        Write(0x8000, A);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _n = _z = A;
        Write(0x8000, A);
        Back();
        return;
    }

    private void SwapCHR_7FFB1()
    {
        Write(0xA000, A);
        A = (byte)(A >> 1);
        Write(0xA000, A);
        A = (byte)(A >> 1);
        Write(0xA000, A);
        A = (byte)(A >> 1);
        Write(0xA000, A);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _n = _z = A;
        Write(0xA000, A);
        Back();
        return;
    }

    private void SwapToPRG0_7FFC5()
    {
        A = 0x00;
        _n = _z = A;
        if (A == 0) { SwapPRG_7FFCC(); return; }
        SwapToSavedPRG_7FFC9(); return;
    }

    private void SwapToSavedPRG_7FFC9()
    {
        A = R[0x769];
        _n = _z = A;
        SwapPRG_7FFCC(); return;
    }

    private void SwapPRG_7FFCC()
    {
        Write(0xE000, A);
        A = (byte)(A >> 1);
        Write(0xE000, A);
        A = (byte)(A >> 1);
        Write(0xE000, A);
        A = (byte)(A >> 1);
        Write(0xE000, A);
        C = (A & 1) != 0;
        A = (byte)(A >> 1);
        _n = _z = A;
        Write(0xE000, A);
        Back();
        return;
    }

    private bool GoIn7(int at)
    {
        switch (at)
        {
            case 0xC032: LBank6Code0_7C032(); return true;
            case 0xC07B: TheFrame(); return true;
            case 0xC1B6: At_7C1B6(); return true;
            case 0xC1C1: RelatedToSound_7C1C1(); return true;
            case 0xC1CD: RelatedToPausePaneRoutine_7C1CD(); return true;
            case 0xC1DD: At_7C1DD(); return true;
            case 0xC220: At_7C220(); return true;
            case 0xC24F: At_7C24F(); return true;
            case 0xC258: At_7C258(); return true;
            case 0xC295: SetItemRAMBitTo0Bits03_7C295(); return true;
            case 0xC2A6: At_7C2A6(); return true;
            case 0xC2B3: At_7C2B3(); return true;
            case 0xC2CA: At_7C2CA(); return true;
            case 0xC2E6: At_7C2E6(); return true;
            case 0xC31E: At_7C31E(); return true;
            case 0xC33C: At_7C33C(); return true;
            case 0xC34F: At_7C34F(); return true;
            case 0xC358: ResetNumberOfLivesTo3_7C358(); return true;
            case 0xC360: At_7C360(); return true;
            case 0xC364: At_7C364(); return true;
            case 0xC376: At_7C376(); return true;
            case 0xC37C: At_7C37C(); return true;
            case 0xC382: At_7C382(); return true;
            case 0xC388: At_7C388(); return true;
            case 0xC38D: At_7C38D(); return true;
            case 0xC397: At_7C397(); return true;
            case 0xC3A5: At_7C3A5(); return true;
            case 0xC3B5: LoadLivesRemainingScreen_7C3B5(); return true;
            case 0xC3E2: At_7C3E2(); return true;
            case 0xC3E6: At_7C3E6(); return true;
            case 0xC3ED: At_7C3ED(); return true;
            case 0xC3F5: At_7C3F5(); return true;
            case 0xC410: At_7C410(); return true;
            case 0xC41E: At_7C41E(); return true;
            case 0xC4A4: At_7C4A4(); return true;
            case 0xC4CB: LoadPlace(); return true;
            case 0xC62F: At_7C62F(); return true;
            case 0xC63E: At_7C63E(); return true;
            case 0xC644: TakeElevatorExit_7C644(); return true;
            case 0xC67C: At_7C67C(); return true;
            case 0xC68A: At_7C68A(); return true;
            case 0xC690: At_7C690(); return true;
            case 0xC6EE: At_7C6EE(); return true;
            case 0xC6EF: RelatedToLinkFalling_7C6EF(); return true;
            case 0xC70C: At_7C70C(); return true;
            case 0xC71A: FlashingEffectLengthWhenLinkDies_7C71A(); return true;
            case 0xC722: At_7C722(); return true;
            case 0xC72D: At_7C72D(); return true;
            case 0xC755: ProcessMapData_7C755(); return true;
            case 0xC819: SetAddyForAreaLayerTilesUsing10C_7C819(); return true;
            case 0xC82B: At_7C82B(); return true;
            case 0xC89D: At_7C89D(); return true;
            case 0xC912: At_7C912(); return true;
            case 0xC927: SetAddressForSmallObject_7C927(); return true;
            case 0xC944: SetRAMAddressForObject0E0F_7C944(); return true;
            case 0xC947: SetRamAddyForObject0E0F_7C947(); return true;
            case 0xC95C: At_7C95C(); return true;
            case 0xC95F: At_7C95F(); return true;
            case 0xC988: CheckForSkipObjectE0_7C988(); return true;
            case 0xC9A5: At_7C9A5(); return true;
            case 0xC9EE: At_7C9EE(); return true;
            case 0xCA17: At_7CA17(); return true;
            case 0xCA1B: At_7CA1B(); return true;
            case 0xCA24: At_7CA24(); return true;
            case 0xCA71: At_7CA71(); return true;
            case 0xCA72: At_7CA72(); return true;
            case 0xCA85: At_7CA85(); return true;
            case 0xCB18: LCB18FillHpOrMpToFullProvideXRegisterMaybe_7CB18(); return true;
            case 0xCB27: At_7CB27(); return true;
            case 0xCB35: At_7CB35(); return true;
            case 0xCB59: At_7CB59(); return true;
            case 0xCC40: At_7CC40(); return true;
            case 0xCC50: At_7CC50(); return true;
            case 0xCC85: At_7CC85(); return true;
            case 0xCC88: At_7CC88(); return true;
            case 0xCC97: GetAreaCodeEnterCodeAndDirection_7CC97(); return true;
            case 0xCCB3: GoOutside_7CCB3(); return true;
            case 0xCD19: At_7CD19(); return true;
            case 0xCD40: At_7CD40(); return true;
            case 0xCF05: At_7CF05(); return true;
            case 0xCF21: LCF21SaveGameWhenChooseSAVEwhenDeadMaybe_7CF21(); return true;
            case 0xCF30: FUNCTIONCONVERT706And707ToRx5plusW_7CF30(); return true;
            case 0xCF3C: At_7CF3C(); return true;
            case 0xCF4C: TakeSideExit_7CF4C(); return true;
            case 0xCFEC: At_7CFEC(); return true;
            case 0xCFF3: At_7CFF3(); return true;
            case 0xCFF6: At_7CFF6(); return true;
            case 0xCFF8: At_7CFF8(); return true;
            case 0xCFFC: TakeDoorExit_7CFFC(); return true;
            case 0xD000: At_7D000(); return true;
            case 0xD002: At_7D002(); return true;
            case 0xD03D: MuteMusicWhenLoadingBetweenAreas_7D03D(); return true;
            case 0xD041: At_7D041(); return true;
            case 0xD042: At_7D042(); return true;
            case 0xD04D: At_7D04D(); return true;
            case 0xD05B: SetPPUMacroForPalettes_7D05B(); return true;
            case 0xD0B8: At_7D0B8(); return true;
            case 0xD0FC: At_7D0FC(); return true;
            case 0xD11A: At_7D11A(); return true;
            case 0xD120: At_7D120(); return true;
            case 0xD150: At_7D150(); return true;
            case 0xD158: At_7D158(); return true;
            case 0xD15C: At_7D15C(); return true;
            case 0xD168: At_7D168(); return true;
            case 0xD174: At_7D174(); return true;
            case 0xD18D: At_7D18D(); return true;
            case 0xD195: At_7D195(); return true;
            case 0xD19A: At_7D19A(); return true;
            case 0xD19B: ApplyGravityMotion_7D19B(); return true;
            case 0xD1CE: XYMovementsRoutine_7D1CE(); return true;
            case 0xD20A: At_7D20A(); return true;
            case 0xD247: At_7D247(); return true;
            case 0xD24C: RemoveAllSprites_7D24C(); return true;
            case 0xD250: RemoveAllSpritesExceptSprite0_7D250(); return true;
            case 0xD252: At_7D252(); return true;
            case 0xD25E: At_7D25E(); return true;
            case 0xD261: EraseNameTable1_7D261(); return true;
            case 0xD263: EraseNameTable0_7D263(); return true;
            case 0xD266: EraseNameTables0and1SetScrollTo00_7D266(); return true;
            case 0xD269: At_7D269(); return true;
            case 0xD27D: At_7D27D(); return true;
            case 0xD281: ResetMemoryRanges_7D281(); return true;
            case 0xD293: At_7D293(); return true;
            case 0xD29C: SetMemory3004FFAnd00DFToZero_7D29C(); return true;
            case 0xD2EB: At_7D2EB(); return true;
            case 0xD2EC: At_7D2EC(); return true;
            case 0xD323: At_7D323(); return true;
            case 0xD346: ControllersInput_7D346(); return true;
            case 0xD367: ControllersInputCapture_7D367(); return true;
            case 0xD382: JmpToRoutineAtIndex073DInTableAddressFromTheTopO_7D382(); return true;
            case 0xD385: PullAddrFromTableFollowingThisJSRWithIndexOfAThe_7D385(); return true;
            case 0xD3CC: CheckIfLinkDied0494Linkdeath_7D3CC(); return true;
            case 0xD55E: At_7D55E(); return true;
            case 0xD56C: At_7D56C(); return true;
            case 0xD56D: At_7D56D(); return true;
            case 0xD5A7: At_7D5A7(); return true;
            case 0xD5DA: At_7D5DA(); return true;
            case 0xD603: At_7D603(); return true;
            case 0xD624: At_7D624(); return true;
            case 0xD625: At_7D625(); return true;
            case 0xD6C0: At_7D6C0(); return true;
            case 0xD6C1: LinkCollisionDetection_7D6C1(); return true;
            case 0xD6CA: EnemyEveryFrameRoutine_7D6CA(); return true;
            case 0xD6D6: JUMPSTOE_7D6D6(); return true;
            case 0xD6DF: EnemyRoutines1Deeler_7D6DF(); return true;
            case 0xD78F: EnemyRoutines1BagoBagoGenerator_7D78F(); return true;
            case 0xD7E1: EnemyRoutines1BagoBago0_7D7E1(); return true;
            case 0xD808: At_7D808(); return true;
            case 0xD812: At_7D812(); return true;
            case 0xD818: At_7D818(); return true;
            case 0xD838: BagoBagoAndOctorok_7D838(); return true;
            case 0xD842: EnemyRoutines1BagoBago1_7D842(); return true;
            case 0xD848: At_7D848(); return true;
            case 0xD86C: ShootRock_7D86C(); return true;
            case 0xD885: At_7D885(); return true;
            case 0xD888: EnemyRoutines1Octorok_7D888(); return true;
            case 0xD8C2: EnemyRoutines1Elevator_7D8C2(); return true;
            case 0xD91E: EnemyRoutines1Fairy_7D91E(); return true;
            case 0xD959: EnemyRoutines1RedJar_7D959(); return true;
            case 0xD991: EnemyRoutines1LockedDoor_7D991(); return true;
            case 0xD9FD: At_7D9FD(); return true;
            case 0xDA02: EnemyStopsWhenHit_7DA02(); return true;
            case 0xDA0C: EnemyRoutines1Bot_7DA0C(); return true;
            case 0xDA2B: EnemyRoutines1Bit_7DA2B(); return true;
            case 0xDA47: EnemyRoutines1Myu_7DA47(); return true;
            case 0xDA54: At_7DA54(); return true;
            case 0xDAC1: FloorYPosition_7DAC1(); return true;
            case 0xDAC7: At_7DAC7(); return true;
            case 0xDACF: EnemyRoutines1Moa_7DACF(); return true;
            case 0xDB53: EnemyRoutines1AcheAndAcheman_7DB53(); return true;
            case 0xDBCE: SpawnNewProjectile_7DBCE(); return true;
            case 0xDBFB: SpawnNewBubbleOrRock_7DBFB(); return true;
            case 0xDBFD: At_7DBFD(); return true;
            case 0xDC15: EnemyRoutines1RaisingBubbles_7DC15(); return true;
            case 0xDC4F: DesertRocksInitializationRoutine_7DC4F(); return true;
            case 0xDC91: DetermineEnemyFacingDirectionRelativeToLink_7DC91(); return true;
            case 0xDCAE: At_7DCAE(); return true;
            case 0xDD34: At_7DD34(); return true;
            case 0xDD3D: At_7DD3D(); return true;
            case 0xDD47: RemoveEnemyOrItem_7DD47(); return true;
            case 0xDD6C: At_7DD6C(); return true;
            case 0xDE20: At_7DE20(); return true;
            case 0xDE3D: At_7DE3D(); return true;
            case 0xDE40: At_7DE40(); return true;
            case 0xDE54: At_7DE54(); return true;
            case 0xDE6C: At_7DE6C(); return true;
            case 0xDEB8: SimpleHorizontalMovement_7DEB8(); return true;
            case 0xDEBE: Gravity_7DEBE(); return true;
            case 0xDEC8: SimpleVerticalMovement_7DEC8(); return true;
            case 0xDECE: At_7DECE(); return true;
            case 0xDED4: At_7DED4(); return true;
            case 0xDEE7: SetTileAndMoveRight1Column_7DEE7(); return true;
            case 0xDF01: At_7DF01(); return true;
            case 0xDF3F: At_7DF3F(); return true;
            case 0xDF4A: SetTileAndGoDown1RowIn2x2TilesUnits_7DF4A(); return true;
            case 0xDF4C: At_7DF4C(); return true;
            case 0xDF56: At_7DF56(); return true;
            case 0xDF58: At_7DF58(); return true;
            case 0xDF79: ForestChopWithHammer_7DF79(); return true;
            case 0xDFD1: At_7DFD1(); return true;
            case 0xDFD2: At_7DFD2(); return true;
            case 0xDFDB: At_7DFDB(); return true;
            case 0xDFE4: Set0E0FPointerAccordingToObjectGroup_7DFE4(); return true;
            case 0xDFEF: OverworldBoundariesMountainOrWaterBank1_7DFEF(); return true;
            case 0xDFF8: CheckForHiddenPalaceSpotBank1_7DFF8(); return true;
            case 0xE001: At_7E001(); return true;
            case 0xE01B: TurnPalacesIntoStoneBank1_7E01B(); return true;
            case 0xE024: At_7E024(); return true;
            case 0xE030: At_7E030(); return true;
            case 0xE070: At_7E070(); return true;
            case 0xE079: RelatedToLinkFallingInLavaWater_7E079(); return true;
            case 0xE187: At_7E187(); return true;
            case 0xE18A: At_7E18A(); return true;
            case 0xE19D: At_7E19D(); return true;
            case 0xE1B8: At_7E1B8(); return true;
            case 0xE1BE: At_7E1BE(); return true;
            case 0xE1DD: RelatedToBreakableBlock_7E1DD(); return true;
            case 0xE1E6: RelatedToBreakableBlocks_7E1E6(); return true;
            case 0xE292: FindNextFree41AXOrSomethingAndWriteToAssociated_7E292(); return true;
            case 0xE2EF: LinkHitRoutine_7E2EF(); return true;
            case 0xE30D: At_7E30D(); return true;
            case 0xE371: At_7E371(); return true;
            case 0xE38C: At_7E38C(); return true;
            case 0xE399: SetLinksRecoil_7E399(); return true;
            case 0xE3B1: At_7E3B1(); return true;
            case 0xE3B3: At_7E3B3(); return true;
            case 0xE3B8: At_7E3B8(); return true;
            case 0xE3B9: At_7E3B9(); return true;
            case 0xE431: At_7E431(); return true;
            case 0xE441: At_7E441(); return true;
            case 0xE469: At_7E469(); return true;
            case 0xE48A: At_7E48A(); return true;
            case 0xE48B: At_7E48B(); return true;
            case 0xE4BC: At_7E4BC(); return true;
            case 0xE4D9: At_7E4D9(); return true;
            case 0xE558: At_7E558(); return true;
            case 0xE563: At_7E563(); return true;
            case 0xE579: At_7E579(); return true;
            case 0xE5BA: At_7E5BA(); return true;
            case 0xE5F2: At_7E5F2(); return true;
            case 0xE5F3: CheckIfShieldProtectsFromSwordHit_7E5F3(); return true;
            case 0xE616: At_7E616(); return true;
            case 0xE617: At_7E617(); return true;
            case 0xE654: At_7E654(); return true;
            case 0xE677: SwordHitDetectionMaybeProbablyPartOfItAtLeast_7E677(); return true;
            case 0xE694: At_7E694(); return true;
            case 0xE6A6: At_7E6A6(); return true;
            case 0xE6AC: At_7E6AC(); return true;
            case 0xE6AD: At_7E6AD(); return true;
            case 0xE6E8: At_7E6E8(); return true;
            case 0xE726: At_7E726(); return true;
            case 0xE771: GetItem_7E771(); return true;
            case 0xE880: MonsterDeath_7E880(); return true;
            case 0xE8EB: ChangeEnemyFacingDirectionAndXVelocity_7E8EB(); return true;
            case 0xE942: At_7E942(); return true;
            case 0xE94C: At_7E94C(); return true;
            case 0xE975: At_7E975(); return true;
            case 0xE9A2: At_7E9A2(); return true;
            case 0xE9D8: At_7E9D8(); return true;
            case 0xE9F9: IdemMaybe_7E9F9(); return true;
            case 0xEA14: At_7EA14(); return true;
            case 0xEA18: At_7EA18(); return true;
            case 0xEA1C: At_7EA1C(); return true;
            case 0xEA1E: At_7EA1E(); return true;
            case 0xEA24: At_7EA24(); return true;
            case 0xEA31: At_7EA31(); return true;
            case 0xEA32: At_7EA32(); return true;
            case 0xEAE8: GenericCollisionTestWithLevelObjects_7EAE8(); return true;
            case 0xEBEF: At_7EBEF(); return true;
            case 0xEBF0: LinksDisplayRoutine_7EBF0(); return true;
            case 0xEC02: At_7EC02(); return true;
            case 0xECEA: At_7ECEA(); return true;
            case 0xED7A: SwordSlashDisplayMaybe_7ED7A(); return true;
            case 0xEF03: At_7EF03(); return true;
            case 0xEF06: At_7EF06(); return true;
            case 0xEF08: At_7EF08(); return true;
            case 0xEF11: Display_7EF11(); return true;
            case 0xEF47: EnemyRoutines2Elevator_7EF47(); return true;
            case 0xEF91: EnemyRoutines2BotAndBit_7EF91(); return true;
            case 0xEFC2: EnemyRoutines2Myu_7EFC2(); return true;
            case 0xEFD2: EnemyRoutines2Unknown_7EFD2(); return true;
            case 0xEFF2: EnemyRoutines2Moa_7EFF2(); return true;
            case 0xF027: EnemyRoutines2Deeler_7F027(); return true;
            case 0xF0A8: EnemyRoutines2Octorok_7F0A8(); return true;
            case 0xF0B9: EnemyRoutines2BagoBago_7F0B9(); return true;
            case 0xF0BB: At_7F0BB(); return true;
            case 0xF0C6: At_7F0C6(); return true;
            case 0xF0CC: At_7F0CC(); return true;
            case 0xF0D7: At_7F0D7(); return true;
            case 0xF0DD: EnemyRoutines2Fairy_7F0DD(); return true;
            case 0xF112: EnemyRoutines2RedJar_7F112(); return true;
            case 0xF13A: EnemyRoutines2LockedDoor_7F13A(); return true;
            case 0xF17E: EnemyRoutines2AcheAndAcheman_7F17E(); return true;
            case 0xF1B5: At_7F1B5(); return true;
            case 0xF1D7: At_7F1D7(); return true;
            case 0xF1F4: At_7F1F4(); return true;
            case 0xF216: At_7F216(); return true;
            case 0xF236: At_7F236(); return true;
            case 0xF27D: At_7F27D(); return true;
            case 0xF2D3: At_7F2D3(); return true;
            case 0xFD82: At_7FD82(); return true;
            case 0xFE76: At_7FE76(); return true;
            case 0xFE87: Code54FlashTextQUITRedAndWhite_7FE87(); return true;
            case 0xFED0: At_7FED0(); return true;
            case 0xFF70: Reset_7FF70(); return true;
            case 0xFF9D: ConfigureMMC1_7FF9D(); return true;
            case 0xFFB1: SwapCHR_7FFB1(); return true;
            case 0xFFC5: SwapToPRG0_7FFC5(); return true;
            case 0xFFC9: SwapToSavedPRG_7FFC9(); return true;
            case 0xFFCC: SwapPRG_7FFCC(); return true;
        }
        return false;
    }
}
