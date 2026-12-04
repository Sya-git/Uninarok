# PlayerJob

- **Kind:** Enum compartilhado
- **Underlying type:** `short`
- **Description:** Ids de classe de jogador usados pela rede (`CharInfo.Class`) e pelo catálogo de sprites (corpos, tabelas de classe, slots de equipamento). Os ids de monstro, NPC, homúnculo e mercenário são outro espaço de ids e não são membros.
- **Source of the values:** os três cabeçalhos do enum `e_class` do Hercules (`src/common/mmo.h`): `src/common/class.h` (`JOB_ENUM_VALUE(NAME, id, msg)`), `class_hidden.h` (segundas formas de classes montadas) e `class_special.h` (classes específicas de sexo e dois marcadores de faixa). Nome do membro = `JOB_` + a constante do Hercules. O Hercules 2026.09 não tem 4ª classes. Escrito à mão; conferido com o `JTtbl` do cliente pelo `PlayerJobTests`.

| Name | Value | Description |
|---|---:|---|
| `JOB_NOVICE` | `0` | Nome nas mensagens: `JOB_NOVICE` (`class.h`). |
| `JOB_SWORDMAN` | `1` | Nome nas mensagens: `JOB_SWORDMAN` (`class.h`). |
| `JOB_MAGE` | `2` | Nome nas mensagens: `JOB_MAGE` (`class.h`). |
| `JOB_ARCHER` | `3` | Nome nas mensagens: `JOB_ARCHER` (`class.h`). |
| `JOB_ACOLYTE` | `4` | Nome nas mensagens: `JOB_ACOLYTE` (`class.h`). |
| `JOB_MERCHANT` | `5` | Nome nas mensagens: `JOB_MERCHANT` (`class.h`). |
| `JOB_THIEF` | `6` | Nome nas mensagens: `JOB_THIEF` (`class.h`). |
| `JOB_KNIGHT` | `7` | Nome nas mensagens: `JOB_KNIGHT` (`class.h`). |
| `JOB_PRIEST` | `8` | Nome nas mensagens: `JOB_PRIEST` (`class.h`). |
| `JOB_WIZARD` | `9` | Nome nas mensagens: `JOB_WIZARD` (`class.h`). |
| `JOB_BLACKSMITH` | `10` | Nome nas mensagens: `JOB_BLACKSMITH` (`class.h`). |
| `JOB_HUNTER` | `11` | Nome nas mensagens: `JOB_HUNTER` (`class.h`). |
| `JOB_ASSASSIN` | `12` | Nome nas mensagens: `JOB_ASSASSIN` (`class.h`). |
| `JOB_KNIGHT2` | `13` | Segunda forma (montada); name in messages: `JOB_KNIGHT` (`class_hidden.h`). |
| `JOB_CRUSADER` | `14` | Nome nas mensagens: `JOB_CRUSADER` (`class.h`). |
| `JOB_MONK` | `15` | Nome nas mensagens: `JOB_MONK` (`class.h`). |
| `JOB_SAGE` | `16` | Nome nas mensagens: `JOB_SAGE` (`class.h`). |
| `JOB_ROGUE` | `17` | Nome nas mensagens: `JOB_ROGUE` (`class.h`). |
| `JOB_ALCHEMIST` | `18` | Nome nas mensagens: `JOB_ALCHEMIST` (`class.h`). |
| `JOB_BARD` | `19` | Nome nas mensagens: `JOB_BARD` (`class_special.h`). |
| `JOB_DANCER` | `20` | Nome nas mensagens: `JOB_DANCER` (`class_special.h`). |
| `JOB_CRUSADER2` | `21` | Segunda forma (montada); name in messages: `JOB_CRUSADER` (`class_hidden.h`). |
| `JOB_WEDDING` | `22` | Nome nas mensagens: `JOB_WEDDING` (`class.h`). |
| `JOB_SUPER_NOVICE` | `23` | Nome nas mensagens: `JOB_SUPER_NOVICE` (`class.h`). |
| `JOB_GUNSLINGER` | `24` | Nome nas mensagens: `JOB_GUNSLINGER` (`class.h`). |
| `JOB_NINJA` | `25` | Nome nas mensagens: `JOB_NINJA` (`class.h`). |
| `JOB_XMAS` | `26` | Nome nas mensagens: `JOB_XMAS` (`class.h`). |
| `JOB_SUMMER` | `27` | Nome nas mensagens: `JOB_SUMMER` (`class.h`). |
| `JOB_MAX_BASIC` | `28` | Marcador de faixa, não uma classe (`class_special.h`). |
| `JOB_2004_BEGIN` | `4000` | Marcador de faixa, não uma classe (`class_special.h`). |
| `JOB_NOVICE_HIGH` | `4001` | Nome nas mensagens: `JOB_NOVICE_HIGH` (`class.h`). |
| `JOB_SWORDMAN_HIGH` | `4002` | Nome nas mensagens: `JOB_SWORDMAN_HIGH` (`class.h`). |
| `JOB_MAGE_HIGH` | `4003` | Nome nas mensagens: `JOB_MAGE_HIGH` (`class.h`). |
| `JOB_ARCHER_HIGH` | `4004` | Nome nas mensagens: `JOB_ARCHER_HIGH` (`class.h`). |
| `JOB_ACOLYTE_HIGH` | `4005` | Nome nas mensagens: `JOB_ACOLYTE_HIGH` (`class.h`). |
| `JOB_MERCHANT_HIGH` | `4006` | Nome nas mensagens: `JOB_MERCHANT_HIGH` (`class.h`). |
| `JOB_THIEF_HIGH` | `4007` | Nome nas mensagens: `JOB_THIEF_HIGH` (`class.h`). |
| `JOB_LORD_KNIGHT` | `4008` | Nome nas mensagens: `JOB_LORD_KNIGHT` (`class.h`). |
| `JOB_HIGH_PRIEST` | `4009` | Nome nas mensagens: `JOB_HIGH_PRIEST` (`class.h`). |
| `JOB_HIGH_WIZARD` | `4010` | Nome nas mensagens: `JOB_HIGH_WIZARD` (`class.h`). |
| `JOB_WHITESMITH` | `4011` | Nome nas mensagens: `JOB_WHITESMITH` (`class.h`). |
| `JOB_SNIPER` | `4012` | Nome nas mensagens: `JOB_SNIPER` (`class.h`). |
| `JOB_ASSASSIN_CROSS` | `4013` | Nome nas mensagens: `JOB_ASSASSIN_CROSS` (`class.h`). |
| `JOB_LORD_KNIGHT2` | `4014` | Segunda forma (montada); name in messages: `JOB_LORD_KNIGHT` (`class_hidden.h`). |
| `JOB_PALADIN` | `4015` | Nome nas mensagens: `JOB_PALADIN` (`class.h`). |
| `JOB_CHAMPION` | `4016` | Nome nas mensagens: `JOB_CHAMPION` (`class.h`). |
| `JOB_PROFESSOR` | `4017` | Nome nas mensagens: `JOB_PROFESSOR` (`class.h`). |
| `JOB_STALKER` | `4018` | Nome nas mensagens: `JOB_STALKER` (`class.h`). |
| `JOB_CREATOR` | `4019` | Nome nas mensagens: `JOB_CREATOR` (`class.h`). |
| `JOB_CLOWN` | `4020` | Nome nas mensagens: `JOB_CLOWN` (`class_special.h`). |
| `JOB_GYPSY` | `4021` | Nome nas mensagens: `JOB_GYPSY` (`class_special.h`). |
| `JOB_PALADIN2` | `4022` | Segunda forma (montada); name in messages: `JOB_PALADIN` (`class_hidden.h`). |
| `JOB_BABY` | `4023` | Nome nas mensagens: `JOB_BABY` (`class.h`). |
| `JOB_BABY_SWORDMAN` | `4024` | Nome nas mensagens: `JOB_BABY_SWORDMAN` (`class.h`). |
| `JOB_BABY_MAGE` | `4025` | Nome nas mensagens: `JOB_BABY_MAGE` (`class.h`). |
| `JOB_BABY_ARCHER` | `4026` | Nome nas mensagens: `JOB_BABY_ARCHER` (`class.h`). |
| `JOB_BABY_ACOLYTE` | `4027` | Nome nas mensagens: `JOB_BABY_ACOLYTE` (`class.h`). |
| `JOB_BABY_MERCHANT` | `4028` | Nome nas mensagens: `JOB_BABY_MERCHANT` (`class.h`). |
| `JOB_BABY_THIEF` | `4029` | Nome nas mensagens: `JOB_BABY_THIEF` (`class.h`). |
| `JOB_BABY_KNIGHT` | `4030` | Nome nas mensagens: `JOB_BABY_KNIGHT` (`class.h`). |
| `JOB_BABY_PRIEST` | `4031` | Nome nas mensagens: `JOB_BABY_PRIEST` (`class.h`). |
| `JOB_BABY_WIZARD` | `4032` | Nome nas mensagens: `JOB_BABY_WIZARD` (`class.h`). |
| `JOB_BABY_BLACKSMITH` | `4033` | Nome nas mensagens: `JOB_BABY_BLACKSMITH` (`class.h`). |
| `JOB_BABY_HUNTER` | `4034` | Nome nas mensagens: `JOB_BABY_HUNTER` (`class.h`). |
| `JOB_BABY_ASSASSIN` | `4035` | Nome nas mensagens: `JOB_BABY_ASSASSIN` (`class.h`). |
| `JOB_BABY_KNIGHT2` | `4036` | Segunda forma (montada); name in messages: `JOB_BABY_KNIGHT` (`class_hidden.h`). |
| `JOB_BABY_CRUSADER` | `4037` | Nome nas mensagens: `JOB_BABY_CRUSADER` (`class.h`). |
| `JOB_BABY_MONK` | `4038` | Nome nas mensagens: `JOB_BABY_MONK` (`class.h`). |
| `JOB_BABY_SAGE` | `4039` | Nome nas mensagens: `JOB_BABY_SAGE` (`class.h`). |
| `JOB_BABY_ROGUE` | `4040` | Nome nas mensagens: `JOB_BABY_ROGUE` (`class.h`). |
| `JOB_BABY_ALCHEMIST` | `4041` | Nome nas mensagens: `JOB_BABY_ALCHEMIST` (`class.h`). |
| `JOB_BABY_BARD` | `4042` | Nome nas mensagens: `JOB_BABY_BARD` (`class_special.h`). |
| `JOB_BABY_DANCER` | `4043` | Nome nas mensagens: `JOB_BABY_DANCER` (`class_special.h`). |
| `JOB_BABY_CRUSADER2` | `4044` | Segunda forma (montada); name in messages: `JOB_BABY_CRUSADER` (`class_hidden.h`). |
| `JOB_SUPER_BABY` | `4045` | Nome nas mensagens: `JOB_SUPER_BABY` (`class.h`). |
| `JOB_TAEKWON` | `4046` | Nome nas mensagens: `JOB_TAEKWON` (`class.h`). |
| `JOB_STAR_GLADIATOR` | `4047` | Nome nas mensagens: `JOB_STAR_GLADIATOR` (`class.h`). |
| `JOB_STAR_GLADIATOR2` | `4048` | Segunda forma (montada); name in messages: `JOB_STAR_GLADIATOR` (`class_hidden.h`). |
| `JOB_SOUL_LINKER` | `4049` | Nome nas mensagens: `JOB_SOUL_LINKER` (`class.h`). |
| `JOB_GANGSI` | `4050` | Nome nas mensagens: `JOB_GANGSI` (`class.h`). |
| `JOB_DEATH_KNIGHT` | `4051` | Nome nas mensagens: `JOB_DEATH_KNIGHT` (`class.h`). |
| `JOB_DARK_COLLECTOR` | `4052` | Nome nas mensagens: `JOB_DARK_COLLECTOR` (`class.h`). |
| `JOB_RUNE_KNIGHT` | `4054` | Nome nas mensagens: `JOB_RUNE_KNIGHT` (`class.h`). |
| `JOB_WARLOCK` | `4055` | Nome nas mensagens: `JOB_WARLOCK` (`class.h`). |
| `JOB_RANGER` | `4056` | Nome nas mensagens: `JOB_RANGER` (`class.h`). |
| `JOB_ARCH_BISHOP` | `4057` | Nome nas mensagens: `JOB_ARCH_BISHOP` (`class.h`). |
| `JOB_MECHANIC` | `4058` | Nome nas mensagens: `JOB_MECHANIC` (`class.h`). |
| `JOB_GUILLOTINE_CROSS` | `4059` | Nome nas mensagens: `JOB_GUILLOTINE_CROSS` (`class.h`). |
| `JOB_RUNE_KNIGHT_T` | `4060` | Nome nas mensagens: `JOB_RUNE_KNIGHT_T` (`class.h`). |
| `JOB_WARLOCK_T` | `4061` | Nome nas mensagens: `JOB_WARLOCK_T` (`class.h`). |
| `JOB_RANGER_T` | `4062` | Nome nas mensagens: `JOB_RANGER_T` (`class.h`). |
| `JOB_ARCH_BISHOP_T` | `4063` | Nome nas mensagens: `JOB_ARCH_BISHOP_T` (`class.h`). |
| `JOB_MECHANIC_T` | `4064` | Nome nas mensagens: `JOB_MECHANIC_T` (`class.h`). |
| `JOB_GUILLOTINE_CROSS_T` | `4065` | Nome nas mensagens: `JOB_GUILLOTINE_CROSS_T` (`class.h`). |
| `JOB_ROYAL_GUARD` | `4066` | Nome nas mensagens: `JOB_ROYAL_GUARD` (`class.h`). |
| `JOB_SORCERER` | `4067` | Nome nas mensagens: `JOB_SORCERER` (`class.h`). |
| `JOB_MINSTREL` | `4068` | Nome nas mensagens: `JOB_MINSTREL` (`class_special.h`). |
| `JOB_WANDERER` | `4069` | Nome nas mensagens: `JOB_WANDERER` (`class_special.h`). |
| `JOB_SURA` | `4070` | Nome nas mensagens: `JOB_SURA` (`class.h`). |
| `JOB_GENETIC` | `4071` | Nome nas mensagens: `JOB_GENETIC` (`class.h`). |
| `JOB_SHADOW_CHASER` | `4072` | Nome nas mensagens: `JOB_SHADOW_CHASER` (`class.h`). |
| `JOB_ROYAL_GUARD_T` | `4073` | Nome nas mensagens: `JOB_ROYAL_GUARD_T` (`class.h`). |
| `JOB_SORCERER_T` | `4074` | Nome nas mensagens: `JOB_SORCERER_T` (`class.h`). |
| `JOB_MINSTREL_T` | `4075` | Nome nas mensagens: `JOB_MINSTREL_T` (`class_special.h`). |
| `JOB_WANDERER_T` | `4076` | Nome nas mensagens: `JOB_WANDERER_T` (`class_special.h`). |
| `JOB_SURA_T` | `4077` | Nome nas mensagens: `JOB_SURA_T` (`class.h`). |
| `JOB_GENETIC_T` | `4078` | Nome nas mensagens: `JOB_GENETIC_T` (`class.h`). |
| `JOB_SHADOW_CHASER_T` | `4079` | Nome nas mensagens: `JOB_SHADOW_CHASER_T` (`class.h`). |
| `JOB_RUNE_KNIGHT2` | `4080` | Segunda forma (montada); name in messages: `JOB_RUNE_KNIGHT` (`class_hidden.h`). |
| `JOB_RUNE_KNIGHT_T2` | `4081` | Segunda forma (montada); name in messages: `JOB_RUNE_KNIGHT_T` (`class_hidden.h`). |
| `JOB_ROYAL_GUARD2` | `4082` | Segunda forma (montada); name in messages: `JOB_ROYAL_GUARD` (`class_hidden.h`). |
| `JOB_ROYAL_GUARD_T2` | `4083` | Segunda forma (montada); name in messages: `JOB_ROYAL_GUARD_T` (`class_hidden.h`). |
| `JOB_RANGER2` | `4084` | Segunda forma (montada); name in messages: `JOB_RANGER` (`class_hidden.h`). |
| `JOB_RANGER_T2` | `4085` | Segunda forma (montada); name in messages: `JOB_RANGER_T` (`class_hidden.h`). |
| `JOB_MECHANIC2` | `4086` | Segunda forma (montada); name in messages: `JOB_MECHANIC` (`class_hidden.h`). |
| `JOB_MECHANIC_T2` | `4087` | Segunda forma (montada); name in messages: `JOB_MECHANIC_T` (`class_hidden.h`). |
| `JOB_RUNE_KNIGHT3` | `4088` | Segunda forma (montada); name in messages: `JOB_RUNE_KNIGHT` (`class_hidden.h`). |
| `JOB_RUNE_KNIGHT4` | `4089` | Segunda forma (montada); name in messages: `JOB_RUNE_KNIGHT` (`class_hidden.h`). |
| `JOB_RUNE_KNIGHT5` | `4090` | Segunda forma (montada); name in messages: `JOB_RUNE_KNIGHT` (`class_hidden.h`). |
| `JOB_RUNE_KNIGHT6` | `4091` | Segunda forma (montada); name in messages: `JOB_RUNE_KNIGHT` (`class_hidden.h`). |
| `JOB_RUNE_KNIGHT7` | `4092` | Segunda forma (montada); name in messages: `JOB_RUNE_KNIGHT` (`class_hidden.h`). |
| `JOB_RUNE_KNIGHT8` | `4093` | Segunda forma (montada); name in messages: `JOB_RUNE_KNIGHT` (`class_hidden.h`). |
| `JOB_RUNE_KNIGHT9` | `4094` | Segunda forma (montada); name in messages: `JOB_RUNE_KNIGHT` (`class_hidden.h`). |
| `JOB_RUNE_KNIGHT10` | `4095` | Segunda forma (montada); name in messages: `JOB_RUNE_KNIGHT` (`class_hidden.h`). |
| `JOB_BABY_RUNE` | `4096` | Nome nas mensagens: `JOB_BABY_RUNE` (`class.h`). |
| `JOB_BABY_WARLOCK` | `4097` | Nome nas mensagens: `JOB_BABY_WARLOCK` (`class.h`). |
| `JOB_BABY_RANGER` | `4098` | Nome nas mensagens: `JOB_BABY_RANGER` (`class.h`). |
| `JOB_BABY_BISHOP` | `4099` | Nome nas mensagens: `JOB_BABY_BISHOP` (`class.h`). |
| `JOB_BABY_MECHANIC` | `4100` | Nome nas mensagens: `JOB_BABY_MECHANIC` (`class.h`). |
| `JOB_BABY_CROSS` | `4101` | Nome nas mensagens: `JOB_BABY_CROSS` (`class.h`). |
| `JOB_BABY_GUARD` | `4102` | Nome nas mensagens: `JOB_BABY_GUARD` (`class.h`). |
| `JOB_BABY_SORCERER` | `4103` | Nome nas mensagens: `JOB_BABY_SORCERER` (`class.h`). |
| `JOB_BABY_MINSTREL` | `4104` | Nome nas mensagens: `JOB_BABY_MINSTREL` (`class_special.h`). |
| `JOB_BABY_WANDERER` | `4105` | Nome nas mensagens: `JOB_BABY_WANDERER` (`class_special.h`). |
| `JOB_BABY_SURA` | `4106` | Nome nas mensagens: `JOB_BABY_SURA` (`class.h`). |
| `JOB_BABY_GENETIC` | `4107` | Nome nas mensagens: `JOB_BABY_GENETIC` (`class.h`). |
| `JOB_BABY_CHASER` | `4108` | Nome nas mensagens: `JOB_BABY_CHASER` (`class.h`). |
| `JOB_BABY_RUNE2` | `4109` | Segunda forma (montada); name in messages: `JOB_BABY_RUNE` (`class_hidden.h`). |
| `JOB_BABY_GUARD2` | `4110` | Segunda forma (montada); name in messages: `JOB_BABY_GUARD` (`class_hidden.h`). |
| `JOB_BABY_RANGER2` | `4111` | Segunda forma (montada); name in messages: `JOB_BABY_RANGER` (`class_hidden.h`). |
| `JOB_BABY_MECHANIC2` | `4112` | Segunda forma (montada); name in messages: `JOB_BABY_MECHANIC` (`class_hidden.h`). |
| `JOB_THIRD_LAST` | `4113` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_SUPER_NOVICE_E` | `4190` | Nome nas mensagens: `JOB_SUPER_NOVICE_E` (`class.h`). |
| `JOB_SUPER_BABY_E` | `4191` | Nome nas mensagens: `JOB_SUPER_BABY_E` (`class.h`). |
| `JOB_KAGEROU` | `4211` | Nome nas mensagens: `JOB_KAGEROU` (`class_special.h`). |
| `JOB_OBORO` | `4212` | Nome nas mensagens: `JOB_OBORO` (`class_special.h`). |
| `JOB_REBELLION` | `4215` | Nome nas mensagens: `JOB_REBELLION` (`class.h`). |
| `JOB_SUMMONER` | `4218` | Nome nas mensagens: `JOB_SUMMONER` (`class.h`). |
| `JOB_DUMMY4219` | `4219` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_BABY_SUMMONER` | `4220` | Nome nas mensagens: `JOB_BABY_SUMMONER` (`class.h`). |
| `JOB_DUMMY4221` | `4221` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_BABY_NINJA` | `4222` | Nome nas mensagens: `JOB_BABY_NINJA` (`class.h`). |
| `JOB_BABY_KAGEROU` | `4223` | Nome nas mensagens: `JOB_BABY_KAGEROU` (`class_special.h`). |
| `JOB_BABY_OBORO` | `4224` | Nome nas mensagens: `JOB_BABY_OBORO` (`class_special.h`). |
| `JOB_BABY_TAEKWON` | `4225` | Nome nas mensagens: `JOB_BABY_TAEKWON` (`class.h`). |
| `JOB_BABY_STAR_GLADIATOR` | `4226` | Nome nas mensagens: `JOB_BABY_STAR_GLADIATOR` (`class.h`). |
| `JOB_BABY_SOUL_LINKER` | `4227` | Nome nas mensagens: `JOB_BABY_SOUL_LINKER` (`class.h`). |
| `JOB_BABY_GUNSLINGER` | `4228` | Nome nas mensagens: `JOB_BABY_GUNSLINGER` (`class.h`). |
| `JOB_BABY_REBELLION` | `4229` | Nome nas mensagens: `JOB_BABY_REBELLION` (`class.h`). |
| `JOB_DUMMY4230` | `4230` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_DUMMY4231` | `4231` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_DUMMY4232` | `4232` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_DUMMY4233` | `4233` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_DUMMY4234` | `4234` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_DUMMY4235` | `4235` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_DUMMY4236` | `4236` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_DUMMY4237` | `4237` | Segunda forma (montada); name in messages: `UNKNOWN_JOB` (`class_hidden.h`). |
| `JOB_BABY_STAR_GLADIATOR2` | `4238` | Segunda forma (montada); name in messages: `JOB_BABY_STAR_GLADIATOR` (`class_hidden.h`). |
| `JOB_STAR_EMPEROR` | `4239` | Nome nas mensagens: `JOB_STAR_EMPEROR` (`class.h`). |
| `JOB_SOUL_REAPER` | `4240` | Nome nas mensagens: `JOB_SOUL_REAPER` (`class.h`). |
| `JOB_BABY_STAR_EMPEROR` | `4241` | Nome nas mensagens: `JOB_BABY_STAR_EMPEROR` (`class.h`). |
| `JOB_BABY_SOUL_REAPER` | `4242` | Nome nas mensagens: `JOB_BABY_SOUL_REAPER` (`class.h`). |
