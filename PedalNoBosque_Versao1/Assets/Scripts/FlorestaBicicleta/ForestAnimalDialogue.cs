using System.Collections.Generic;
using UnityEngine;
using FlorestaTopDown;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Personalidade e micro-histórias curtas por espécie (inspirado em Mail Time).
    /// Mantém falas acolhedoras, educativas e sem incentivar alimentação inadequada na vida real.
    /// </summary>
    public static class ForestAnimalDialogue
    {
        public static string GetSatisfiedLine(ParkSpriteFactory.AnimalKind kind, string fallbackName)
        {
            switch (kind)
            {
                case ParkSpriteFactory.AnimalKind.Esquilo:
                    return "Esquilo: Minhas reservas pro outono estão garantidas! Olha ali na terra fofa!";
                case ParkSpriteFactory.AnimalKind.Coelho:
                    return "Coelho: Que delícia! Agora vou descansar bem quentinho na minha toca.";
                case ParkSpriteFactory.AnimalKind.Cervo:
                    return "Cervo: Obrigado pela calma, amiga! A clareira fica mais serena com você.";
                case ParkSpriteFactory.AnimalKind.FilhoteUrso:
                    return "Ursinhos: Oba! Melzinho natural! Vamos brincar perto das árvores!";
                case ParkSpriteFactory.AnimalKind.Passarinhos:
                    return "Passarinhos: Piu-piu! Energia de sobra para cantar lá no alto das copas!";
                case ParkSpriteFactory.AnimalKind.Ourico:
                    return "Ouriço: Eu era tímido, mas você trouxe tanta gentileza para a trilha!";
                case ParkSpriteFactory.AnimalKind.Guaxinim:
                    return "Guaxinim: Lavei direitinho no riacho! Melhor lanche do bosque!";
                case ParkSpriteFactory.AnimalKind.Castor:
                    return "Castor: Agora tenho força para cuidar das tábuas da ponte do rio!";
                case ParkSpriteFactory.AnimalKind.Sapo:
                    return "Sapo: Coax! A água do vale hoje está fresquinha e cheia de vida!";
                case ParkSpriteFactory.AnimalKind.CorujaNoturna:
                    return "Coruja: Poucos pedalam sob as estrelas... Você ouve a sabedoria da noite.";
                case ParkSpriteFactory.AnimalKind.Raposa:
                    return "Raposa: Você pedalou devagar e respeitou meu espaço. Ganhou minha confiança!";
                case ParkSpriteFactory.AnimalKind.Quati:
                    return "Quati: Que alegria! O bando inteiro vai adorar saber da sua visita!";
                case ParkSpriteFactory.AnimalKind.Gato:
                    return "Miau! Adorei a companhia! Vou correr um pouco ao lado da bicicleta!";
                case ParkSpriteFactory.AnimalKind.Lobo:
                    return "Lobo: Você mostrou respeito pela floresta. Serei seu amigo guardião na trilha!";
                default:
                    return $"{fallbackName}: Muito obrigado pelo carinho na trilha!";
            }
        }

        public static string GetAteMoreLine(ParkSpriteFactory.AnimalKind kind, int eaten, int required)
        {
            switch (kind)
            {
                case ParkSpriteFactory.AnimalKind.Esquilo:
                    return $"Esquilo: Humm! Guardando mais uma ({eaten}/{required})!";
                case ParkSpriteFactory.AnimalKind.Coelho:
                    return $"Coelho: Croc-croc! Tão fresquinho ({eaten}/{required})!";
                case ParkSpriteFactory.AnimalKind.Castor:
                    return $"Castor: Que reforço bom pra obra da ponte ({eaten}/{required})!";
                case ParkSpriteFactory.AnimalKind.CorujaNoturna:
                    return $"Coruja: Uma pausa serena sob a lua ({eaten}/{required}).";
                case ParkSpriteFactory.AnimalKind.Lobo:
                    return $"Lobo: Aos poucos confio mais em você ({eaten}/{required}).";
                default:
                    return $"Nham! Que carinho bom ({eaten}/{required})!";
            }
        }
    }
}
